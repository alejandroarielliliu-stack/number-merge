using System.Collections;
using System.Numerics;
using NumberDrop.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public sealed class GameOverView : OverlayView
    {
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text recordsLabel;
        [SerializeField] private TMP_Text highestLabel;
        [SerializeField] private TMP_Text recordIndicator;
        [SerializeField] private Button undoButton;
        [SerializeField] private TMP_Text modeRightLabel;
        [SerializeField] private TMP_Text dayValueLabel;
        [SerializeField] private TMP_Text weekValueLabel;
        [SerializeField] private TMP_Text allTimeValueLabel;
        [SerializeField] private CanvasGroup[] staggeredPills;

        private Coroutine _staggerRoutine;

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
            CanvasGroup[] pills)
        {
            modeRightLabel = modeRight;
            dayValueLabel = dayValue;
            weekValueLabel = weekValue;
            allTimeValueLabel = allTimeValue;
            staggeredPills = pills;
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
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.FormatScore(score);
            if (dayValueLabel != null) dayValueLabel.text = TileValueFormatter.FormatScore(score);
            if (weekValueLabel != null) weekValueLabel.text = TileValueFormatter.FormatScore(score);
            if (allTimeValueLabel != null) allTimeValueLabel.text = TileValueFormatter.FormatScore(score);
            base.Show();
            PlayPillStagger();
        }

        public void Show(GameSession session)
        {
            if (session == null) return;
            string scoreText = TileValueFormatter.FormatScore(session.Score);
            string dayText = TileValueFormatter.FormatScore(session.Records.DailyScore);
            string weekText = TileValueFormatter.FormatScore(session.Records.WeeklyScore);
            string bestText = TileValueFormatter.FormatScore(session.Records.GlobalScore);
            if (scoreLabel != null) scoreLabel.text = scoreText;
            if (recordsLabel != null) recordsLabel.text = "RÉCORD " + bestText + "   SEMANA " + weekText;
            if (highestLabel != null) highestLabel.text = "FICHA MÁX. " + TileValueFormatter.Format(session.Records.HighestTile);
            if (modeRightLabel != null)
            {
                switch (session.Rules.Difficulty)
                {
                    case Domain.GameDifficulty.Easy: modeRightLabel.text = "FÁCIL"; break;
                    case Domain.GameDifficulty.Hard: modeRightLabel.text = "DIFÍCIL"; break;
                    default: modeRightLabel.text = "MEDIO"; break;
                }
            }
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
            base.Show();
            PlayPillStagger();
        }

        public override void Hide()
        {
            if (_staggerRoutine != null) { StopCoroutine(_staggerRoutine); _staggerRoutine = null; }
            base.Hide();
        }

        private void PlayPillStagger()
        {
            if (staggeredPills == null || staggeredPills.Length == 0) return;
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled)
            {
                for (int i = 0; i < staggeredPills.Length; i++)
                    if (staggeredPills[i] != null) staggeredPills[i].alpha = 1f;
                return;
            }
            if (_staggerRoutine != null) StopCoroutine(_staggerRoutine);
            _staggerRoutine = StartCoroutine(StaggerPillsRoutine());
        }

        private IEnumerator StaggerPillsRoutine()
        {
            for (int i = 0; i < staggeredPills.Length; i++)
                if (staggeredPills[i] != null) staggeredPills[i].alpha = 0f;

            for (int i = 0; i < staggeredPills.Length; i++)
            {
                CanvasGroup pill = staggeredPills[i];
                if (pill == null) continue;
                float elapsed = 0f;
                const float duration = 0.14f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    pill.alpha = Mathf.Clamp01(elapsed / duration);
                    yield return null;
                }
                pill.alpha = 1f;
            }
            _staggerRoutine = null;
        }
    }
}
