using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Scoring", fileName = "ScoringConfig")]
    public sealed class ScoringConfig : ValidatedConfigAsset
    {
        [SerializeField] private int firstWaveIndex = 1;
        [SerializeField] private int waveOffset = 3;
        [SerializeField] private int divisor = 4;
        [TextArea, SerializeField] private string formula = "floor(resultValue × (wave + 3) / 4)";

        public int FirstWaveIndex { get { return firstWaveIndex; } }
        public int WaveOffset { get { return waveOffset; } }
        public int Divisor { get { return divisor; } }
        public string Formula { get { return formula; } }

        public void ApplyDefaults()
        {
            firstWaveIndex = 1;
            waveOffset = 3;
            divisor = 4;
            formula = "floor(resultValue × (wave + 3) / 4)";
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (firstWaveIndex != 1 || waveOffset != 3 || divisor != 4)
            {
                errors.Add("Scoring documentation must match Domain: wave starts at 1 and uses (wave + 3) / 4.");
            }

            if (string.IsNullOrWhiteSpace(formula))
            {
                errors.Add("Scoring formula documentation is required.");
            }
        }
    }
}
