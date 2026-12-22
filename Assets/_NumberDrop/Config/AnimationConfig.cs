using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Animation", fileName = "AnimationConfig")]
    public sealed class AnimationConfig : ValidatedConfigAsset
    {
        public const float V2MergeConvergeDuration = 0.17f;
        public const float V2MergeResultPulseDuration = 0.145f;
        public const float DefaultDropDuration = 0.26f;
        public const float DefaultLandingDuration = 0.085f;
        public const float DefaultMergeConvergeDuration = 0.136f;
        public const float DefaultMergeResultPulseDuration = 0.116f;
        public const float DefaultPostMergeDelay = 0f;
        public const float DefaultCascadeWaveDelay = 0.05f;
        public const float DefaultFloatingScoreDuration = 0.42f;
        public const float DefaultSpawnScale = 0.82f;
        [Min(0f), SerializeField] private float dropDuration = DefaultDropDuration;
        [Min(0f), SerializeField] private float landingDuration = DefaultLandingDuration;
        [Min(0f), SerializeField] private float mergeConvergeDuration = DefaultMergeConvergeDuration;
        [Min(0f), SerializeField] private float mergeResultPulseDuration = DefaultMergeResultPulseDuration;
        [Min(0f), SerializeField] private float postMergeDelay = DefaultPostMergeDelay;
        [Min(0f), SerializeField] private float cascadeWaveDelay = DefaultCascadeWaveDelay;
        [Min(0.1f), SerializeField] private float floatingScoreDuration = DefaultFloatingScoreDuration;
        [SerializeField] private AnimationCurve dropCurve = CreateDefaultDropCurve();
        [SerializeField] private AnimationCurve mergeCurve = CreateDefaultMergeCurve();
        [Min(0.01f), SerializeField] private float spawnScale = DefaultSpawnScale;
        [Min(0f), SerializeField] private float shakeIntensity = 8f;
        [Min(0f), SerializeField] private float shakeDuration = 0.12f;

        public float DropDuration { get { return dropDuration; } }
        public float LandingDuration { get { return landingDuration; } }
        public float MergeConvergeDuration { get { return mergeConvergeDuration; } }
        public float MergeResultPulseDuration { get { return mergeResultPulseDuration; } }
        public float PostMergeDelay { get { return postMergeDelay; } }
        public float CascadeWaveDelay { get { return cascadeWaveDelay; } }
        public float FloatingScoreDuration { get { return floatingScoreDuration; } }
        public float MergeDuration { get { return mergeConvergeDuration; } }
        public float BetweenWavesDuration { get { return cascadeWaveDelay; } }
        public float TotalMergeWaveDuration
        {
            get { return mergeConvergeDuration + mergeResultPulseDuration + postMergeDelay; }
        }
        public AnimationCurve DropCurve { get { return dropCurve; } }
        public AnimationCurve MergeCurve { get { return mergeCurve; } }
        public float SpawnScale { get { return spawnScale; } }
        public float ShakeIntensity { get { return shakeIntensity; } }
        public float ShakeDuration { get { return shakeDuration; } }

        public void ApplyDefaults()
        {
            dropDuration = DefaultDropDuration;
            landingDuration = DefaultLandingDuration;
            mergeConvergeDuration = DefaultMergeConvergeDuration;
            mergeResultPulseDuration = DefaultMergeResultPulseDuration;
            postMergeDelay = DefaultPostMergeDelay;
            cascadeWaveDelay = DefaultCascadeWaveDelay;
            floatingScoreDuration = DefaultFloatingScoreDuration;
            dropCurve = CreateDefaultDropCurve();
            mergeCurve = CreateDefaultMergeCurve();
            spawnScale = DefaultSpawnScale;
            shakeIntensity = 8f;
            shakeDuration = 0.12f;
        }

        public static AnimationCurve CreateDefaultDropCurve()
        {
            // Gravity-like motion: readable at release and decisively faster near impact.
            return CreateAcceleratingCurve(0.10f, 1.90f);
        }

        public static AnimationCurve CreateDefaultMergeCurve()
        {
            // The absorbed blocks start moving immediately, then gather speed into the hit.
            return CreateAcceleratingCurve(0.45f, 1.55f);
        }

        private static AnimationCurve CreateAcceleratingCurve(
            float startTangent,
            float endTangent)
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f, startTangent, startTangent),
                new Keyframe(1f, 1f, endTangent, endTangent));
        }

        public void SetDurationsForTests(float drop, float landing, float merge, float betweenWaves)
        {
            dropDuration = drop;
            landingDuration = landing;
            mergeConvergeDuration = merge;
            cascadeWaveDelay = betweenWaves;
        }

        public void SetMergeTimingsForTests(
            float converge,
            float resultPulse,
            float postDelay,
            float waveDelay,
            float scoreDuration)
        {
            mergeConvergeDuration = converge;
            mergeResultPulseDuration = resultPulse;
            postMergeDelay = postDelay;
            cascadeWaveDelay = waveDelay;
            floatingScoreDuration = scoreDuration;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (dropDuration < 0f || landingDuration < 0f ||
                mergeConvergeDuration < 0f || mergeResultPulseDuration < 0f ||
                postMergeDelay < 0f || cascadeWaveDelay < 0f)
            {
                errors.Add("Animation durations cannot be negative.");
            }

            if (floatingScoreDuration < 0.1f)
                errors.Add("Floating score duration must remain legible.");
            if (dropCurve == null || mergeCurve == null) errors.Add("Animation curves are required.");
            if (spawnScale <= 0f) errors.Add("Spawn scale must be positive.");
            if (shakeIntensity < 0f || shakeDuration < 0f) errors.Add("Shake values cannot be negative.");
        }
    }
}
