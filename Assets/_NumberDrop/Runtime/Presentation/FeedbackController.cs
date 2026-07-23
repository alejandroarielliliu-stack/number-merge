using NumberDrop.Config;
using NumberDrop.Infrastructure;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public sealed class FeedbackController : MonoBehaviour
    {
        [SerializeField] private ScreenShakeController shake;
        [SerializeField] private AnimationConfig animationConfig;
        private UserSettingsService _settings;

        public void Configure(ScreenShakeController screenShake, AnimationConfig config, UserSettingsService settings)
        { shake = screenShake; animationConfig = config; _settings = settings; }

        public void OnMergeWave(int mergeCount)
        {
            if (mergeCount <= 0 || shake == null) return;
            UserSettings settings = _settings == null ? null : _settings.Current;
            if (settings != null && !settings.Feedback.ScreenShake) return;
            float intensity = animationConfig == null ? 8f : animationConfig.ShakeIntensity;
            float duration = animationConfig == null ? 0.12f : animationConfig.ShakeDuration;
            shake.Play(intensity, duration);
            // Haptics remain a deliberately inert platform seam until native feedback is approved.
        }
    }
}
