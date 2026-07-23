using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Generator", fileName = "GeneratorConfig")]
    public sealed class GeneratorConfig : ValidatedConfigAsset
    {
        [SerializeField] private int[] initialValues = { 2, 4, 8, 16, 32 };
        [SerializeField] private float[] normalWeights = { 38f, 30f, 18f, 10f, 4f };
        [SerializeField] private float[] hardWeights = { 25f, 27f, 23f, 17f, 8f };
        [SerializeField] private int startingMaximum = 32;
        [SerializeField] private int firstUnlockThreshold = 128;
        [SerializeField] private int initialGrowthFactor = 4;
        [SerializeField] private float extendedWeightMultiplier = 0.5f;

        public int[] InitialValues { get { return (int[])initialValues.Clone(); } }
        public float[] NormalWeights { get { return (float[])normalWeights.Clone(); } }
        public float[] HardWeights { get { return (float[])hardWeights.Clone(); } }
        public int StartingMaximum { get { return startingMaximum; } }
        public int FirstUnlockThreshold { get { return firstUnlockThreshold; } }
        public int InitialGrowthFactor { get { return initialGrowthFactor; } }
        public float ExtendedWeightMultiplier { get { return extendedWeightMultiplier; } }

        public void ApplyDefaults()
        {
            initialValues = new[] { 2, 4, 8, 16, 32 };
            normalWeights = new[] { 38f, 30f, 18f, 10f, 4f };
            hardWeights = new[] { 25f, 27f, 23f, 17f, 8f };
            startingMaximum = 32;
            firstUnlockThreshold = 128;
            initialGrowthFactor = 4;
            extendedWeightMultiplier = 0.5f;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            ValidateValues(errors);
            ValidateWeights(normalWeights, "Normal", errors);
            ValidateWeights(hardWeights, "Hard", errors);
            if (startingMaximum != 32) errors.Add("Starting maximum must be 32.");
            if (firstUnlockThreshold != 128) errors.Add("First unlock threshold must be 128.");
            if (initialGrowthFactor != 4) errors.Add("Initial growth factor must be 4.");
            if (!Mathf.Approximately(extendedWeightMultiplier, 0.5f))
            {
                errors.Add("Extended value weight multiplier must be exactly 0.5.");
            }
        }

        private void ValidateValues(List<string> errors)
        {
            int[] expected = { 2, 4, 8, 16, 32 };
            if (initialValues == null || initialValues.Length != expected.Length)
            {
                errors.Add("Initial values must contain 2, 4, 8, 16 and 32.");
                return;
            }

            for (int i = 0; i < expected.Length; i++)
            {
                if (initialValues[i] != expected[i])
                {
                    errors.Add("Initial values must be ordered as 2, 4, 8, 16, 32.");
                    return;
                }
            }
        }

        private static void ValidateWeights(float[] values, string label, List<string> errors)
        {
            if (values == null || values.Length != 5)
            {
                errors.Add(label + " weights must contain exactly five entries.");
                return;
            }

            float total = 0f;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] <= 0f)
                {
                    errors.Add(label + " weights must be positive.");
                    return;
                }

                total += values[i];
            }

            if (!Mathf.Approximately(total, 100f))
            {
                errors.Add(label + " initial weights must total 100.");
            }
        }
    }
}
