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
        public bool IsFeedbackActive
        {
            get
            {
                return (effects != null && effects.IsActive) ||
                    (shake != null && shake.IsActive);
            }
        }

        public void Configure(ScreenShakeController screenShake, AnimationConfig config, UserSettingsService settings)
        {
            shake = screenShake;
            animationConfig = config;
            _settings = settings;
            if (effects != null && animationConfig != null)
                effects.SetFloatingScoreDuration(animationConfig.FloatingScoreDuration);
        }

        public void ConfigureEffects(MergeFeedbackPool pool)
        {
            effects = pool;
            if (effects != null && animationConfig != null)
                effects.SetFloatingScoreDuration(animationConfig.FloatingScoreDuration);
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (effects != null) effects.SetPlaybackSpeed(speed);
            if (shake != null) shake.SetPlaybackSpeed(speed);
        }

        public void OnMergeWave(int mergeCount)
        {
            // Compatibility seam: each merge contains at least a survivor and one absorbed tile.
            PlayMergeShake(Mathf.Max(0, mergeCount) * 2, 1);
        }

        private void PlayMergeShake(int affectedTileCount, int waveIndex)
        {
            if (affectedTileCount <= 0 || shake == null) return;
            UserSettings settings = _settings == null ? null : _settings.Current;
            if (settings != null && !settings.Feedback.ScreenShake) return;
            float baseIntensity = animationConfig == null ? 8f : animationConfig.ShakeIntensity;
            float baseDuration = animationConfig == null ? 0.12f : animationConfig.ShakeDuration;
            float intensity = baseIntensity * GetShakeIntensityMultiplier(affectedTileCount, waveIndex);
            float duration = baseDuration * GetShakeDurationMultiplier(affectedTileCount, waveIndex);
            shake.Play(intensity, duration);
            // Haptics remain a deliberately inert platform seam until native feedback is approved.
        }

        public static float GetShakeIntensityMultiplier(int affectedTileCount, int waveIndex)
        {
            int extraTiles = Mathf.Clamp(affectedTileCount - 2, 0, 4);
            int extraWaves = Mathf.Clamp(waveIndex - 1, 0, 4);
            return Mathf.Clamp(0.40f + extraTiles * 0.10f + extraWaves * 0.08f, 0.40f, 0.85f);
        }

        public static float GetShakeDurationMultiplier(int affectedTileCount, int waveIndex)
        {
            int extraTiles = Mathf.Clamp(affectedTileCount - 2, 0, 4);
            int extraWaves = Mathf.Clamp(waveIndex - 1, 0, 4);
            return Mathf.Clamp(0.70f + extraTiles * 0.07f + extraWaves * 0.06f, 0.70f, 1.16f);
        }

        public void OnMergeWave(MergeWave wave, BoardView board)
        {
            if (wave == null) return;
            using (MergeMarker.Auto())
            {
                TileMerge[] merges = wave.GetMerges();
                int affectedTileCount = 0;
                for (int i = 0; i < merges.Length; i++)
                    affectedTileCount += merges[i].ComponentSize;
                PlayMergeShake(affectedTileCount, wave.Index);
                if (effects == null || board == null) return;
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

        public void OnLanding(BoardPosition position, Color color, BoardView board)
        {
            if (effects == null || board == null) return;
            effects.PlayLanding(board.GetPosition(position), color);
        }

        public void CancelEffects()
        {
            if (effects != null) effects.CancelAll();
            if (shake != null) shake.Cancel();
        }
    }
}
