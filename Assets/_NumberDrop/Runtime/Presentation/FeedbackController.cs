using NumberDrop.Config;
using NumberDrop.Domain;
using NumberDrop.Infrastructure;
using Unity.Profiling;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public sealed class FeedbackController : MonoBehaviour
    {
        private static readonly ProfilerMarker MergeMarker =
            new ProfilerMarker("NumberDrop.MergeFeedback");
        [SerializeField] private ScreenShakeController shake;
        [SerializeField] private AnimationConfig animationConfig;
        [SerializeField] private MergeFeedbackPool effects;
        private UserSettingsService _settings;

        public void Configure(ScreenShakeController screenShake, AnimationConfig config, UserSettingsService settings)
        { shake = screenShake; animationConfig = config; _settings = settings; }

        public void ConfigureEffects(MergeFeedbackPool pool)
        {
            effects = pool;
        }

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

        public void OnMergeWave(MergeWave wave, BoardView board)
        {
            if (wave == null) return;
            using (MergeMarker.Auto())
            {
                OnMergeWave(wave.MergeCount);
                if (effects == null || board == null) return;
                TileMerge[] merges = wave.GetMerges();
                if (merges.Length == 0) return;
                TileState result = merges[0].SurvivorAfter;
                TileVisualStyle style = board.GetVisualStyle(result.Value);
                effects.Play(
                    board.GetPosition(result.Position),
                    style.Fill,
                    "+" + TileValueFormatter.Format(wave.Score),
                    wave.Index);
            }
        }

        public void CancelEffects()
        {
            if (effects != null) effects.CancelAll();
            if (shake != null) shake.Cancel();
        }
    }
}
