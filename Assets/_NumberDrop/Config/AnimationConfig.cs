using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Animation", fileName = "AnimationConfig")]
    public sealed class AnimationConfig : ValidatedConfigAsset
    {
        [Min(0f), SerializeField] private float dropDuration = 0.30f;
        [Min(0f), SerializeField] private float landingDuration = 0.10f;
        [Min(0f), SerializeField] private float mergeDuration = 0.17f;
        [Min(0f), SerializeField] private float betweenWavesDuration = 0.08f;
        [SerializeField] private AnimationCurve dropCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve mergeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Min(0.01f), SerializeField] private float spawnScale = 0.82f;
        [Min(0f), SerializeField] private float shakeIntensity = 8f;
        [Min(0f), SerializeField] private float shakeDuration = 0.12f;

        public float DropDuration { get { return dropDuration; } }
        public float LandingDuration { get { return landingDuration; } }
        public float MergeDuration { get { return mergeDuration; } }
        public float BetweenWavesDuration { get { return betweenWavesDuration; } }
        public AnimationCurve DropCurve { get { return dropCurve; } }
        public AnimationCurve MergeCurve { get { return mergeCurve; } }
        public float SpawnScale { get { return spawnScale; } }
        public float ShakeIntensity { get { return shakeIntensity; } }
        public float ShakeDuration { get { return shakeDuration; } }

        public void ApplyDefaults()
        {
            dropDuration = 0.30f;
            landingDuration = 0.10f;
            mergeDuration = 0.17f;
            betweenWavesDuration = 0.08f;
            dropCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            mergeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            spawnScale = 0.82f;
            shakeIntensity = 8f;
            shakeDuration = 0.12f;
        }

        public void SetDurationsForTests(float drop, float landing, float merge, float betweenWaves)
        {
            dropDuration = drop;
            landingDuration = landing;
            mergeDuration = merge;
            betweenWavesDuration = betweenWaves;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (dropDuration < 0f || landingDuration < 0f || mergeDuration < 0f || betweenWavesDuration < 0f)
            {
                errors.Add("Animation durations cannot be negative.");
            }

            if (dropCurve == null || mergeCurve == null) errors.Add("Animation curves are required.");
            if (spawnScale <= 0f) errors.Add("Spawn scale must be positive.");
            if (shakeIntensity < 0f || shakeDuration < 0f) errors.Add("Shake values cannot be negative.");
        }
    }
}
