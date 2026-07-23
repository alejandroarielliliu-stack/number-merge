using System.Numerics;
using NumberDrop.Application;
using TMPro;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public sealed class GameOverView : OverlayView
    {
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text recordsLabel;
        [SerializeField] private TMP_Text highestLabel;
        [SerializeField] private TMP_Text recordIndicator;
        public void ConfigureScore(TMP_Text label, TMP_Text records = null, TMP_Text highest = null, TMP_Text indicator = null)
        { scoreLabel = label; recordsLabel = records; highestLabel = highest; recordIndicator = indicator; }
        public void Show(BigInteger score)
        {
            if (scoreLabel != null) scoreLabel.text = "SCORE\n" + TileValueFormatter.Format(score);
            base.Show();
        }
        public void Show(GameSession session)
        {
            if (session == null) return;
            if (scoreLabel != null) scoreLabel.text = "SCORE\n" + TileValueFormatter.Format(session.Score);
            if (recordsLabel != null) recordsLabel.text = "BEST " + TileValueFormatter.Format(session.Records.GlobalScore) +
                "   WEEK " + TileValueFormatter.Format(session.Records.WeeklyScore);
            if (highestLabel != null) highestLabel.text = "HIGHEST " + TileValueFormatter.Format(session.Records.HighestTile);
            if (recordIndicator != null) recordIndicator.text =
                session.Score > BigInteger.Zero && (session.Score == session.Records.GlobalScore || session.Score == session.Records.WeeklyScore)
                    ? "NEW RECORD" : string.Empty;
            base.Show();
        }
    }
}
