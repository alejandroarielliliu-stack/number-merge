using NumberDrop.Domain;
using NumberDrop.Infrastructure;
using TMPro;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public sealed class SettingsView : OverlayView
    {
        [SerializeField] private TMP_Text frameRateLabel;
        [SerializeField] private TMP_Text difficultyLabel;
        [SerializeField] private TMP_Text statusLabel;
        public void ConfigureLabels(TMP_Text fps, TMP_Text difficulty, TMP_Text status = null)
        { frameRateLabel = fps; difficultyLabel = difficulty; statusLabel = status; }
        public void SetFrameRate(int value) { if (frameRateLabel != null) frameRateLabel.text = value + " FPS"; }
        public void SetDifficulty(GameDifficulty value) { if (difficultyLabel != null) difficultyLabel.text = "NEXT: " + value.ToString().ToUpperInvariant(); }
        public void SetStatus(UserSettings settings)
        {
            if (statusLabel == null || settings == null) return;
            statusLabel.text =
                "SHAKE " + OnOff(settings.Feedback.ScreenShake) + "  HAPTICS " + OnOff(settings.Feedback.Haptics) + "\n" +
                "MUSIC " + OnOff(settings.MusicEnabled) + " " + Mathf.RoundToInt(settings.MusicVolume * 100f) + "%  " +
                "FX " + OnOff(settings.EffectsEnabled) + " " + Mathf.RoundToInt(settings.EffectsVolume * 100f) + "%";
        }
        private static string OnOff(bool value) { return value ? "ON" : "OFF"; }
    }
}
