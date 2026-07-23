using System.Numerics;
using NumberDrop.Application;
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
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text bestLabel;
        [SerializeField] private TMP_Text weeklyLabel;
        [SerializeField] private TMP_Text difficultyLabel;
        [SerializeField] private TMP_Text undoLabel;
        [SerializeField] private Button undoButton;
        private Coroutine _scoreRoutine;
        public void Configure(TMP_Text score, TMP_Text best, TMP_Text weekly, TMP_Text difficulty, TMP_Text undo, Button undoControl)
        { scoreLabel = score; bestLabel = best; weeklyLabel = weekly; difficultyLabel = difficulty; undoLabel = undo; undoButton = undoControl; }
        public void Show(GameSession session)
        {
            if (session == null) return;
            using (UpdateMarker.Auto())
            {
                if (scoreLabel != null) scoreLabel.text = TileValueFormatter.Format(session.Score);
                if (bestLabel != null) bestLabel.text = "BEST " + TileValueFormatter.Format(session.Records.GlobalScore);
                if (weeklyLabel != null) weeklyLabel.text = "WEEK " + TileValueFormatter.Format(session.Records.WeeklyScore);
                if (difficultyLabel != null) difficultyLabel.text = session.Rules.Difficulty.ToString().ToUpperInvariant();
                if (undoLabel != null) undoLabel.text = "UNDO ×" + session.UndoUsesRemaining.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (undoButton != null) undoButton.interactable = session.CanUndo;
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
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.Format(authoritative);
        }
        private System.Collections.IEnumerator AnimateScoreRoutine(BigInteger from, BigInteger to, float duration)
        {
            if (duration <= 0f)
            {
                if (scoreLabel != null) scoreLabel.text = TileValueFormatter.Format(to);
                _scoreRoutine = null;
                yield break;
            }
            float elapsed = 0f;
            BigInteger delta = to - from;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                int progress = Mathf.Clamp(Mathf.RoundToInt(elapsed / duration * 1000f), 0, 1000);
                if (scoreLabel != null) scoreLabel.text = TileValueFormatter.Format(from + delta * progress / 1000);
                yield return null;
            }
            if (scoreLabel != null) scoreLabel.text = TileValueFormatter.Format(to);
            _scoreRoutine = null;
        }
    }
}
