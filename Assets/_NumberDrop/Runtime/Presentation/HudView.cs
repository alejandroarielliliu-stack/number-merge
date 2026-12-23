using System.Collections;
using BigInteger = System.Numerics.BigInteger;
using NumberDrop.Application;
using NumberDrop.Domain;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public sealed class HudView : MonoBehaviour
    {
        private static readonly ProfilerMarker UpdateMarker =
            new ProfilerMarker("NumberDrop.HudUpdate");
        private static readonly Color TodayColor = new Color(1f, 0.788f, 0.110f, 1f);
        private static readonly Color WeekColor = new Color(1f, 0.573f, 0.635f, 1f);
        private static readonly Color RecordColor = new Color(0.212f, 0.863f, 0.761f, 1f);
        private static readonly Color UndoActiveColor = new Color(1f, 0.741f, 0.161f, 1f);
        private static readonly Color UndoDisabledColor = new Color(0.255f, 0.290f, 0.325f, 1f);

        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text bestLabel;
        [SerializeField] private TMP_Text weeklyLabel;
        [SerializeField] private TMP_Text weeklyTitleLabel;
        [SerializeField] private TMP_Text difficultyLabel;
        [SerializeField] private TMP_Text undoLabel;
        [SerializeField] private Button undoButton;
        [SerializeField] private RectTransform tickerContent;

        private Coroutine _scoreRoutine;
        private Coroutine _tickerRoutine;
        private BigInteger _dailyBest;
        private BigInteger _weeklyBest;
        private BigInteger _globalBest;
        private int _tickerIndex;

        public bool IsScoreAnimating { get { return _scoreRoutine != null; } }

        public void Configure(TMP_Text score, TMP_Text best, TMP_Text weekly, TMP_Text difficulty, TMP_Text undo, Button undoControl)
        {
            scoreLabel = score;
            bestLabel = best;
            weeklyLabel = weekly;
            difficultyLabel = difficulty;
            undoLabel = undo;
            undoButton = undoControl;
        }

        public void ConfigureTicker(TMP_Text titleLabel, RectTransform contentRoot)
        {
            weeklyTitleLabel = titleLabel;
            tickerContent = contentRoot;
        }

        private void OnEnable()
        {
            if (UnityEngine.Application.isPlaying && _tickerRoutine == null && weeklyTitleLabel != null && weeklyLabel != null)
            {
                _tickerRoutine = StartCoroutine(TickerLoopRoutine());
            }
        }

        private void OnDisable()
        {
            if (_tickerRoutine != null)
            {
                StopCoroutine(_tickerRoutine);
                _tickerRoutine = null;
            }
            if (tickerContent != null) tickerContent.anchoredPosition = Vector2.zero;
        }

        public void Show(GameSession session)
        {
            if (session == null) return;
            using (UpdateMarker.Auto())
            {
                _dailyBest = session.Records.DailyScore;
                _weeklyBest = session.Records.WeeklyScore;
                _globalBest = session.Records.GlobalScore;

                if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(session.Score);
                if (bestLabel != null) bestLabel.text = "RÉCORD " + TileValueFormatter.FormatScore(_globalBest);
                if (difficultyLabel != null)
                    difficultyLabel.text = FormatDifficulty(session.Rules.Difficulty);
                ApplyTickerSlot(_tickerIndex);

                if (undoLabel != null)
                {
                    undoLabel.text = session.UndoUsesRemaining.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if (undoLabel.transform.parent != null)
                        undoLabel.transform.parent.gameObject.SetActive(session.UndoUsesRemaining > 0);
                }
                if (undoButton != null)
                {
                    undoButton.interactable = session.CanUndo;
                    Image bg = undoButton.targetGraphic as Image;
                    if (bg != null) bg.color = session.CanUndo ? UndoActiveColor : UndoDisabledColor;
                }
            }
        }

        public void ShowPreview(
            GameDifficulty difficulty,
            BigInteger score,
            BigInteger dailyBest,
            BigInteger weeklyBest,
            BigInteger globalBest,
            int undoUses = GameRules.MaximumUndoUses)
        {
            _dailyBest = dailyBest;
            _weeklyBest = weeklyBest;
            _globalBest = globalBest;
            _tickerIndex = 0;

            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(score);
            if (bestLabel != null) bestLabel.text = "RÉCORD " + TileValueFormatter.FormatScore(_globalBest);
            if (difficultyLabel != null) difficultyLabel.text = FormatDifficulty(difficulty);
            ApplyTickerSlot(0);

            if (undoLabel != null)
            {
                undoLabel.text = undoUses.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (undoLabel.transform.parent != null)
                    undoLabel.transform.parent.gameObject.SetActive(undoUses > 0);
            }
            if (undoButton != null)
            {
                undoButton.interactable = undoUses > 0;
                Image bg = undoButton.targetGraphic as Image;
                if (bg != null) bg.color = undoUses > 0 ? UndoActiveColor : UndoDisabledColor;
            }
        }

        public void AnimateScore(BigInteger from, BigInteger to, float duration)
        {
            if (_scoreRoutine != null) StopCoroutine(_scoreRoutine);
            _scoreRoutine = StartCoroutine(AnimateScoreRoutine(from, to, duration));
        }

        public void CancelScoreAnimation(BigInteger authoritative)
        {
            if (_scoreRoutine != null) StopCoroutine(_scoreRoutine);
            _scoreRoutine = null;
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(authoritative);
            if (scoreLabel != null) scoreLabel.rectTransform.localScale = Vector3.one;
        }

        public static float ScorePunchScale(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            return 1f + Mathf.Sin(t * Mathf.PI) * 0.04f;
        }

        public static string FormatDifficulty(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Easy: return "MODO FÁCIL";
                case GameDifficulty.Hard: return "MODO DIFÍCIL";
                default: return "MODO MEDIO";
            }
        }

        private void ApplyTickerSlot(int slot)
        {
            if (weeklyLabel == null) return;
            if (weeklyTitleLabel == null)
            {
                weeklyLabel.text = TileValueFormatter.FormatScore(_weeklyBest);
                return;
            }

            int index = ((slot % 3) + 3) % 3;
            switch (index)
            {
                case 0:
                    weeklyTitleLabel.text = "HOY";
                    weeklyTitleLabel.color = TodayColor;
                    weeklyLabel.text = TileValueFormatter.FormatScore(_dailyBest);
                    weeklyLabel.color = TodayColor;
                    break;
                case 1:
                    weeklyTitleLabel.text = "ESTA SEMANA";
                    weeklyTitleLabel.color = WeekColor;
                    weeklyLabel.text = TileValueFormatter.FormatScore(_weeklyBest);
                    weeklyLabel.color = WeekColor;
                    break;
                default:
                    weeklyTitleLabel.text = "RÉCORD";
                    weeklyTitleLabel.color = RecordColor;
                    weeklyLabel.text = TileValueFormatter.FormatScore(_globalBest);
                    weeklyLabel.color = RecordColor;
                    break;
            }
        }

        private IEnumerator TickerLoopRoutine()
        {
            while (true)
            {
                float wait = 0f;
                while (wait < 3.4f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (tickerContent == null)
                {
                    _tickerIndex = (_tickerIndex + 1) % 3;
                    ApplyTickerSlot(_tickerIndex);
                    continue;
                }

                float travel = Mathf.Max(28f, tickerContent.rect.height);
                const float halfDuration = 0.22f;
                float elapsed = 0f;
                while (elapsed < halfDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / halfDuration);
                    float ease = t * t;
                    tickerContent.anchoredPosition = new Vector2(0f, travel * ease);
                    yield return null;
                }

                _tickerIndex = (_tickerIndex + 1) % 3;
                ApplyTickerSlot(_tickerIndex);

                elapsed = 0f;
                while (elapsed < halfDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / halfDuration);
                    float ease = 1f - (1f - t) * (1f - t);
                    tickerContent.anchoredPosition = new Vector2(0f, Mathf.Lerp(-travel, 0f, ease));
                    yield return null;
                }
                tickerContent.anchoredPosition = Vector2.zero;
            }
        }

        private IEnumerator AnimateScoreRoutine(BigInteger from, BigInteger to, float duration)
        {
            if (duration <= 0f)
            {
                if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(to);
                if (scoreLabel != null) scoreLabel.rectTransform.localScale = Vector3.one;
                _scoreRoutine = null;
                yield break;
            }
            float elapsed = 0f;
            BigInteger delta = to - from;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                int progress = Mathf.Clamp(Mathf.RoundToInt(normalizedTime * 1000f), 0, 1000);
                if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(from + delta * progress / 1000);
                if (scoreLabel != null)
                    scoreLabel.rectTransform.localScale = Vector3.one * ScorePunchScale(normalizedTime);
                yield return null;
            }
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(to);
            if (scoreLabel != null) scoreLabel.rectTransform.localScale = Vector3.one;
            _scoreRoutine = null;
        }
    }
}
