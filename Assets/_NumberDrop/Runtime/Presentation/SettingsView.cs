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
        [SerializeField] private TMP_Text effectsLabel;
        [SerializeField] private TMP_Text musicLabel;
        [SerializeField] private TMP_Text shakeLabel;
        [SerializeField] private TMP_Text hapticsLabel;

        public void ConfigureLabels(
            TMP_Text fps,
            TMP_Text difficulty,
            TMP_Text status = null,
            TMP_Text effects = null,
            TMP_Text music = null,
            TMP_Text shake = null,
            TMP_Text haptics = null)
        {
            frameRateLabel = fps;
            difficultyLabel = difficulty;
            statusLabel = status;
            effectsLabel = effects;
            musicLabel = music;
            shakeLabel = shake;
            hapticsLabel = haptics;
        }

        public void SetFrameRate(int value)
        {
            if (frameRateLabel != null) frameRateLabel.text = value + " FPS";
        }

        public void SetDifficulty(GameDifficulty value)
        {
            if (difficultyLabel == null) return;
            string name = value == GameDifficulty.Easy ? "FÁCIL" : (value == GameDifficulty.Hard ? "DIFÍCIL" : "MEDIO");
            difficultyLabel.text = "PRÓXIMA: " + name;
        }

        public void SetStatus(UserSettings settings)
        {
            if (settings == null) return;
            if (shakeLabel != null)
                shakeLabel.text = "VIBRACIÓN: " + OnOff(settings.Feedback.ScreenShake);
            if (hapticsLabel != null)
                hapticsLabel.text = "HÁPTICA: " + OnOff(settings.Feedback.Haptics);
            if (effectsLabel != null)
                effectsLabel.text = "EFECTOS: " + OnOff(settings.EffectsEnabled);
            if (musicLabel != null)
                musicLabel.text = "MÚSICA: " + OnOff(settings.MusicEnabled);
            if (statusLabel == null) return;
            string audioLine = musicLabel != null
                ? "MÚSICA " + OnOff(settings.MusicEnabled) + " " + Mathf.RoundToInt(settings.MusicVolume * 100f) + "%  " +
                  "EFECTOS " + OnOff(settings.EffectsEnabled) + " " + Mathf.RoundToInt(settings.EffectsVolume * 100f) + "%"
                : "EFECTOS " + OnOff(settings.EffectsEnabled) + " " + Mathf.RoundToInt(settings.EffectsVolume * 100f) + "%";
            statusLabel.text =
                "VIBRACIÓN " + OnOff(settings.Feedback.ScreenShake) + "  HÁPTICA " + OnOff(settings.Feedback.Haptics) + "\n" +
                audioLine;
        }

        private static string OnOff(bool value) { return value ? "SÍ" : "NO"; }
    }
}
