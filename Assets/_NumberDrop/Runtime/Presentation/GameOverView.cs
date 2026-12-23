using System.Collections;
using System.Numerics;
using NumberDrop.Application;
using NumberDrop.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Quaternion = UnityEngine.Quaternion;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

namespace NumberDrop.Presentation
{
    public sealed class GameOverView : OverlayView
    {
        public const float Phase1DesaturateDuration = 1.35f;
        public const float Phase2CardFadeDuration = 0.60f;
        public const float Phase3PillStaggerStep = 0.16f;
        public const float Phase3CrownPopDuration = 0.24f;

        [Header("Core Labels")]
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text recordsLabel;
        [SerializeField] private TMP_Text highestLabel;
        [SerializeField] private TMP_Text recordIndicator;
        [SerializeField] private Button undoButton;

        [Header("Reference Summary Card")]
        [SerializeField] private TMP_Text modeLeftLabel;
        [SerializeField] private TMP_Text modeRightLabel;
        [SerializeField] private TMP_Text dayValueLabel;
        [SerializeField] private TMP_Text weekValueLabel;
        [SerializeField] private TMP_Text allTimeValueLabel;
        [SerializeField] private CanvasGroup[] staggeredPills;

        [Header("Sequence & Mascot")]
        [SerializeField] private CanvasGroup modalContentGroup;
        [SerializeField] private RectTransform modalCardRoot;
        [SerializeField] private Image modeEmblemFace;
        [SerializeField] private RectTransform modeEmblemLeftEar;
        [SerializeField] private RectTransform modeEmblemRightEar;
        [SerializeField] private RectTransform modeEmblemLeftBrow;
        [SerializeField] private RectTransform modeEmblemRightBrow;
        [SerializeField] private RectTransform modeEmblemMouth;
        [SerializeField] private RectTransform crownRect;
        [SerializeField] private CanvasGroup crownGroup;
        [SerializeField] private RectTransform rainRoot;
        [SerializeField] private Image[] rainParticles;

        private Coroutine _sequenceRoutine;

        public void ConfigureScore(TMP_Text label, TMP_Text records = null, TMP_Text highest = null, TMP_Text indicator = null)
        {
            scoreLabel = label;
            recordsLabel = records;
            highestLabel = highest;
            recordIndicator = indicator;
        }

        public void ConfigureReferenceCard(
            TMP_Text modeRight,
            TMP_Text dayValue,
            TMP_Text weekValue,
            TMP_Text allTimeValue,
            CanvasGroup[] pills,
            TMP_Text modeLeft = null)
        {
            modeLeftLabel = modeLeft;
            modeRightLabel = modeRight;
            dayValueLabel = dayValue;
            weekValueLabel = weekValue;
            allTimeValueLabel = allTimeValue;
            staggeredPills = pills;
        }

        public void ConfigureSequenceElements(
            CanvasGroup contentGroup,
            RectTransform cardRoot,
            Image emblemFace,
            RectTransform earLeft,
            RectTransform earRight,
            RectTransform browLeft,
            RectTransform browRight,
            RectTransform mouth,
            RectTransform crown,
            CanvasGroup crownAlpha,
            RectTransform rainContainer,
            Image[] rainPool)
        {
            modalContentGroup = contentGroup;
            modalCardRoot = cardRoot;
            modeEmblemFace = emblemFace;
            modeEmblemLeftEar = earLeft;
            modeEmblemRightEar = earRight;
            modeEmblemLeftBrow = browLeft;
            modeEmblemRightBrow = browRight;
            modeEmblemMouth = mouth;
            crownRect = crown;
            crownGroup = crownAlpha;
            rainRoot = rainContainer;
            rainParticles = rainPool;
        }

        public void ConfigureUndo(Button button) { undoButton = button; }

        public void SetUndoAvailable(bool value)
        {
            if (undoButton != null)
            {
                undoButton.interactable = value;
                undoButton.gameObject.SetActive(value);
            }
        }

        public void Show(BigInteger score)
        {
            StopSequence();
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(score);
            if (dayValueLabel != null) dayValueLabel.text = TileValueFormatter.FormatScore(score);
            if (weekValueLabel != null) weekValueLabel.text = TileValueFormatter.FormatScore(score);
            if (allTimeValueLabel != null) allTimeValueLabel.text = TileValueFormatter.FormatScore(score);
            ApplyMascotForDifficulty(GameDifficulty.Hard);
            base.Show();
            SetCompleteVisualState();
        }

        public void Show(GameSession session)
        {
            if (session == null) return;
            StopSequence();
            BindSessionData(session);
            base.Show();
            SetCompleteVisualState();
        }

        public void PlaySequence(GameSession session, BoardView boardView)
        {
            if (session == null) return;
            StopSequence();
            BindSessionData(session);
            base.Show();

            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled)
            {
                if (boardView != null) boardView.SetDesaturation(1f);
                SetCompleteVisualState();
                return;
            }

            _sequenceRoutine = StartCoroutine(GameOverSequenceRoutine(boardView));
        }

        /// <summary>
        /// Deterministic preview for Editor screenshots and tests across the 3 sequence phases:
        /// 0.00..0.45 = Phase 1 (desaturation + grey hollow/solid square rain)
        /// 0.45..0.68 = Phase 2 (warm backdrop + mauve/cream card fade-in)
        /// 0.68..0.92 = Phase 3a (staggered trophy pills 1..3)
        /// 0.92..1.00 = Phase 3b (crown elastic pop above mascot -> complete)
        /// </summary>
        public void ApplySequencePreview(
            float normalizedProgress,
            BoardView boardView,
            GameDifficulty difficulty,
            BigInteger score,
            BigInteger dayBest,
            BigInteger weekBest,
            BigInteger allTimeBest,
            bool showUndo = false)
        {
            StopSequence();
            float p = Mathf.Clamp01(normalizedProgress);
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(score);
            if (dayValueLabel != null) dayValueLabel.text = TileValueFormatter.FormatScore(dayBest);
            if (weekValueLabel != null) weekValueLabel.text = TileValueFormatter.FormatScore(weekBest);
            if (allTimeValueLabel != null) allTimeValueLabel.text = TileValueFormatter.FormatScore(allTimeBest);
            ApplyMascotForDifficulty(difficulty);
            SetUndoAvailable(showUndo);
            base.Show();

            float desat = Mathf.Clamp01(p / 0.36f);
            if (boardView != null) boardView.SetDesaturation(desat);

            // Rain active across 0.0..0.65 (peaking in Phase 1 and tapering through Phase 2)
            float rainElapsed = p * 2.4f;
            float rainEnvelope = p < 0.45f ? 1f : Mathf.Clamp01(1f - (p - 0.45f) / 0.22f);
            UpdateSquareRain(rainElapsed, rainEnvelope);

            // Modal backdrop + card fade in during 0.45..0.68
            float cardT = Mathf.Clamp01((p - 0.45f) / 0.23f);
            float cardEase = 1f - (1f - cardT) * (1f - cardT);
            if (modalContentGroup != null)
            {
                modalContentGroup.alpha = cardEase;
                modalContentGroup.blocksRaycasts = cardEase > 0.05f;
                modalContentGroup.interactable = cardEase > 0.9f;
            }
            if (modalCardRoot != null)
            {
                modalCardRoot.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, cardEase);
            }

            // Staggered pills across 0.68..0.90
            if (staggeredPills != null)
            {
                for (int i = 0; i < staggeredPills.Length; i++)
                {
                    if (staggeredPills[i] == null) continue;
                    float pillStart = 0.68f + i * 0.075f;
                    float pillT = Mathf.Clamp01((p - pillStart) / 0.075f);
                    staggeredPills[i].alpha = pillT;
                }
            }

            // Crown elastic pop across 0.90..1.00
            float crownT = Mathf.Clamp01((p - 0.90f) / 0.10f);
            ApplyCrownVisual(crownT);
        }

        public override void Hide()
        {
            StopSequence();
            HideRainParticles();
            base.Hide();
        }

        public static float EvaluateCrownPopScale(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            if (t < 0.65f)
            {
                float u = t / 0.65f;
                return Mathf.Lerp(0f, 1.22f, 1f - (1f - u) * (1f - u));
            }

            float v = (t - 0.65f) / 0.35f;
            return Mathf.Lerp(1.22f, 1f, v * v * (3f - 2f * v));
        }

        private void BindSessionData(GameSession session)
        {
            string scoreText = TileValueFormatter.FormatScore(session.Score);
            string dayText = TileValueFormatter.FormatScore(session.Records.DailyScore);
            string weekText = TileValueFormatter.FormatScore(session.Records.WeeklyScore);
            string bestText = TileValueFormatter.FormatScore(session.Records.GlobalScore);
            if (scoreLabel != null) scoreLabel.text = scoreText;
            if (recordsLabel != null) recordsLabel.text = "RÉCORD " + bestText + "   SEMANA " + weekText;
            if (highestLabel != null) highestLabel.text = "FICHA MÁX. " + TileValueFormatter.FormatTile(session.Records.HighestTile);
            ApplyMascotForDifficulty(session.Rules.Difficulty);
            if (dayValueLabel != null) dayValueLabel.text = dayText;
            if (weekValueLabel != null) weekValueLabel.text = weekText;
            if (allTimeValueLabel != null) allTimeValueLabel.text = bestText;
            if (recordIndicator != null) recordIndicator.text =
                session.Score > BigInteger.Zero &&
                (session.Score == session.Records.GlobalScore ||
                 session.Score == session.Records.WeeklyScore ||
                 session.Score == session.Records.DailyScore)
                    ? "¡NUEVO RÉCORD!" : string.Empty;
            SetUndoAvailable(session.CanUndo);
        }

        private void ApplyMascotForDifficulty(GameDifficulty difficulty)
        {
            Color accent = StartMenuView.GetDifficultyColor(difficulty);
            string label = difficulty == GameDifficulty.Easy
                ? "FÁCIL"
                : (difficulty == GameDifficulty.Hard ? "DIFÍCIL" : "MEDIO");
            if (modeLeftLabel != null) modeLeftLabel.color = accent;
            if (modeRightLabel != null)
            {
                modeRightLabel.text = label;
                modeRightLabel.color = accent;
            }
            if (modeEmblemFace != null) modeEmblemFace.color = accent;

            bool showHorns = difficulty == GameDifficulty.Hard;
            if (modeEmblemLeftEar != null) modeEmblemLeftEar.gameObject.SetActive(showHorns);
            if (modeEmblemRightEar != null) modeEmblemRightEar.gameObject.SetActive(showHorns);

            float t = StartMenuView.DifficultyToNormalized(difficulty);
            float browY = Mathf.Lerp(9.5f, 4.8f, t);
            float browAngle = Mathf.Lerp(0f, -24f, t);
            float browScaleY = Mathf.Lerp(0.01f, 1f, Mathf.Clamp01((t - 0.15f) * 2.2f));
            if (modeEmblemLeftBrow != null)
            {
                modeEmblemLeftBrow.anchoredPosition = new Vector2(-8.2f, browY);
                modeEmblemLeftBrow.localRotation = Quaternion.Euler(0f, 0f, browAngle);
                modeEmblemLeftBrow.localScale = new Vector3(1f, browScaleY, 1f);
                Image img = modeEmblemLeftBrow.GetComponent<Image>();
                if (img != null) img.color = accent;
            }
            if (modeEmblemRightBrow != null)
            {
                modeEmblemRightBrow.anchoredPosition = new Vector2(8.2f, browY);
                modeEmblemRightBrow.localRotation = Quaternion.Euler(0f, 0f, -browAngle);
                modeEmblemRightBrow.localScale = new Vector3(1f, browScaleY, 1f);
                Image img = modeEmblemRightBrow.GetComponent<Image>();
                if (img != null) img.color = accent;
            }
            if (modeEmblemMouth != null)
            {
                float mouthX = Mathf.Lerp(0f, 2.5f, Mathf.Clamp01((t - 0.35f) / 0.65f));
                float mouthAngle = Mathf.Lerp(0f, 14f, Mathf.Clamp01((t - 0.35f) / 0.65f));
                modeEmblemMouth.anchoredPosition = new Vector2(mouthX, -8.5f);
                modeEmblemMouth.localRotation = Quaternion.Euler(0f, 0f, mouthAngle);
            }
        }

        private void SetCompleteVisualState()
        {
            HideRainParticles();
            if (modalContentGroup != null)
            {
                modalContentGroup.alpha = 1f;
                modalContentGroup.blocksRaycasts = true;
                modalContentGroup.interactable = true;
            }
            if (modalCardRoot != null) modalCardRoot.localScale = Vector3.one;
            if (staggeredPills != null)
            {
                for (int i = 0; i < staggeredPills.Length; i++)
                    if (staggeredPills[i] != null) staggeredPills[i].alpha = 1f;
            }
            ApplyCrownVisual(1f);
        }

        private void ApplyCrownVisual(float normalizedTime)
        {
            float scale = EvaluateCrownPopScale(normalizedTime);
            if (crownGroup != null) crownGroup.alpha = Mathf.Clamp01(normalizedTime * 2.5f);
            if (crownRect != null)
            {
                crownRect.localScale = Vector3.one * scale;
                crownRect.gameObject.SetActive(normalizedTime > 0.001f);
            }
        }

        private IEnumerator GameOverSequenceRoutine(BoardView boardView)
        {
            if (modalContentGroup != null)
            {
                modalContentGroup.alpha = 0f;
                modalContentGroup.blocksRaycasts = false;
                modalContentGroup.interactable = false;
            }
            if (modalCardRoot != null) modalCardRoot.localScale = Vector3.one * 0.94f;
            if (staggeredPills != null)
            {
                for (int i = 0; i < staggeredPills.Length; i++)
                    if (staggeredPills[i] != null) staggeredPills[i].alpha = 0f;
            }
            ApplyCrownVisual(0f);

            // Phase 1: progressive desaturation + hollow & solid grey square rain
            float elapsed = 0f;
            while (elapsed < Phase1DesaturateDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Phase1DesaturateDuration);
                float desatEase = 1f - (1f - t) * (1f - t);
                if (boardView != null) boardView.SetDesaturation(desatEase);
                UpdateSquareRain(elapsed, 1f);
                yield return null;
            }
            if (boardView != null) boardView.SetDesaturation(1f);

            // Phase 2: warm backdrop + mauve/cream card fade-in while rain tapers out
            float phase2 = 0f;
            while (phase2 < Phase2CardFadeDuration)
            {
                phase2 += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(phase2 / Phase2CardFadeDuration);
                float ease = 1f - (1f - t) * (1f - t);
                if (modalContentGroup != null) modalContentGroup.alpha = ease;
                if (modalCardRoot != null) modalCardRoot.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, ease);
                UpdateSquareRain(Phase1DesaturateDuration + phase2, 1f - t);
                yield return null;
            }
            HideRainParticles();
            if (modalContentGroup != null)
            {
                modalContentGroup.alpha = 1f;
                modalContentGroup.blocksRaycasts = true;
                modalContentGroup.interactable = true;
            }
            if (modalCardRoot != null) modalCardRoot.localScale = Vector3.one;

            // Phase 3a: staggered trophy pills
            if (staggeredPills != null)
            {
                for (int i = 0; i < staggeredPills.Length; i++)
                {
                    CanvasGroup pill = staggeredPills[i];
                    if (pill == null) continue;
                    float pillElapsed = 0f;
                    while (pillElapsed < Phase3PillStaggerStep)
                    {
                        pillElapsed += Time.unscaledDeltaTime;
                        pill.alpha = Mathf.Clamp01(pillElapsed / Phase3PillStaggerStep);
                        yield return null;
                    }
                    pill.alpha = 1f;
                }
            }

            // Phase 3b: crown elastic pop above mascot
            float crownElapsed = 0f;
            while (crownElapsed < Phase3CrownPopDuration)
            {
                crownElapsed += Time.unscaledDeltaTime;
                ApplyCrownVisual(crownElapsed / Phase3CrownPopDuration);
                yield return null;
            }
            ApplyCrownVisual(1f);
            _sequenceRoutine = null;
        }

        private void UpdateSquareRain(float elapsedSeconds, float masterAlpha)
        {
            if (rainParticles == null || rainParticles.Length == 0) return;
            if (rainRoot != null) rainRoot.gameObject.SetActive(masterAlpha > 0.01f);
            if (masterAlpha <= 0.01f)
            {
                HideRainParticles();
                return;
            }

            for (int i = 0; i < rainParticles.Length; i++)
            {
                Image sq = rainParticles[i];
                if (sq == null) continue;

                // Deterministic spread across the 5x6 board area
                float h1 = Hash01(i * 17 + 3);
                float h2 = Hash01(i * 31 + 11);
                float h3 = Hash01(i * 53 + 7);
                float h4 = Hash01(i * 71 + 19);

                float cycle = 1.05f + h3 * 0.45f;
                float delay = h4 * 0.65f;
                float localTime = elapsedSeconds - delay;
                if (localTime < 0f)
                {
                    sq.gameObject.SetActive(false);
                    continue;
                }

                float phase = (localTime % cycle) / cycle;
                float fadeIn = Mathf.Clamp01(phase / 0.18f);
                float fadeOut = Mathf.Clamp01((1f - phase) / 0.35f);
                float alpha = fadeIn * fadeOut * masterAlpha * Mathf.Lerp(0.45f, 0.85f, h2);

                float x = Mathf.Lerp(-165f, 165f, h1) + Mathf.Sin(phase * Mathf.PI * 2f + i) * 6f;
                float baseY = Mathf.Lerp(-215f, 130f, h2);
                float y = baseY + phase * Mathf.Lerp(58f, 108f, h3);
                float size = Mathf.Lerp(13f, 24f, h3);

                sq.gameObject.SetActive(alpha > 0.02f);
                RectTransform rect = sq.rectTransform;
                rect.anchoredPosition = new Vector2(x, y);
                rect.sizeDelta = new Vector2(size, size);
                rect.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.08f, fadeIn);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 8f, h4));

                bool isHollow = (i & 1) == 0;
                Color tint = isHollow
                    ? new Color(0.84f, 0.86f, 0.90f, alpha)
                    : new Color(0.74f, 0.77f, 0.82f, alpha * 0.65f);
                sq.color = tint;
            }
        }

        private void HideRainParticles()
        {
            if (rainParticles == null) return;
            for (int i = 0; i < rainParticles.Length; i++)
                if (rainParticles[i] != null) rainParticles[i].gameObject.SetActive(false);
            if (rainRoot != null) rainRoot.gameObject.SetActive(false);
        }

        private void StopSequence()
        {
            if (_sequenceRoutine != null)
            {
                StopCoroutine(_sequenceRoutine);
                _sequenceRoutine = null;
            }
        }

        private static float Hash01(int seed)
        {
            uint x = (uint)seed * 747796405u + 2891336453u;
            x = ((x >> ((int)((x >> 28) + 4))) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x & 0x00FFFFFFu) / 16777215f;
        }
    }
}
