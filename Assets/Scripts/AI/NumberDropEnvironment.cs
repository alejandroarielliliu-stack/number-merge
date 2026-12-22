using System;
using System.Collections.Generic;
using System.Numerics;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.AI
{
    /// <summary>
    /// Owns one isolated logical game and its deterministic episode seed sequence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NumberDropEnvironment : MonoBehaviour
    {
        [SerializeField] private GameDifficulty difficulty = GameDifficulty.Normal;
        [SerializeField] private MergeMode mergeMode = MergeMode.Adjacent;
        [SerializeField, Min(1f)] private float rewardScale = 1024f;
        [SerializeField] private float terminalPenalty = -1f;
        [SerializeField] private int environmentIndex;

        private INumberDropSimulation _simulation;
        private ulong _baseSeed = 1UL;
        private int _episodeIndex;
        private ulong[] _evaluationSeeds;
        private int _evaluationSeedIndex;

        public INumberDropSimulation Simulation
        {
            get
            {
                EnsureSimulation();
                return _simulation;
            }
        }

        public float TerminalPenalty { get { return terminalPenalty; } }
        public int EnvironmentIndex { get { return environmentIndex; } }
        public ulong CurrentSeed { get; private set; }
        public bool HasActiveEpisode { get; private set; }
        public bool IsEvaluation { get { return _evaluationSeeds != null; } }

        public void Configure(
            GameDifficulty selectedDifficulty,
            MergeMode selectedMergeMode,
            int index,
            ulong seed,
            float selectedRewardScale,
            float selectedTerminalPenalty)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (selectedRewardScale <= 0f ||
                float.IsNaN(selectedRewardScale) ||
                float.IsInfinity(selectedRewardScale))
            {
                throw new ArgumentOutOfRangeException(nameof(selectedRewardScale));
            }

            difficulty = selectedDifficulty;
            mergeMode = selectedMergeMode;
            environmentIndex = index;
            _baseSeed = seed;
            rewardScale = selectedRewardScale;
            terminalPenalty = selectedTerminalPenalty;
            _simulation = new NumberDropSimulation(difficulty, mergeMode);
            _episodeIndex = 0;
            _evaluationSeeds = null;
            _evaluationSeedIndex = 0;
            HasActiveEpisode = false;
        }

        public void ConfigureEvaluationSeeds(IList<ulong> seeds)
        {
            if (seeds == null) throw new ArgumentNullException(nameof(seeds));
            _evaluationSeeds = new ulong[seeds.Count];
            for (int i = 0; i < seeds.Count; i++)
            {
                _evaluationSeeds[i] = seeds[i];
            }

            _evaluationSeedIndex = 0;
            HasActiveEpisode = false;
        }

        public bool BeginEpisode()
        {
            EnsureSimulation();
            if (_evaluationSeeds != null)
            {
                if (_evaluationSeedIndex >= _evaluationSeeds.Length)
                {
                    HasActiveEpisode = false;
                    return false;
                }

                CurrentSeed = _evaluationSeeds[_evaluationSeedIndex++];
            }
            else
            {
                CurrentSeed = CreateEpisodeSeed(_baseSeed, environmentIndex, _episodeIndex);
                _episodeIndex++;
            }

            _simulation.Reset(CurrentSeed);
            HasActiveEpisode = true;
            return true;
        }

        public float GetScoreReward(BigInteger scoreGained)
        {
            if (scoreGained < BigInteger.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(scoreGained));
            }

            double scaled = (double)scoreGained / rewardScale;
            if (double.IsInfinity(scaled) || scaled > float.MaxValue)
            {
                return float.MaxValue;
            }

            return (float)scaled;
        }

        public void CompleteEpisode()
        {
            HasActiveEpisode = false;
        }

        public static ulong CreateEpisodeSeed(ulong baseSeed, int environment, int episode)
        {
            if (environment < 0) throw new ArgumentOutOfRangeException(nameof(environment));
            if (episode < 0) throw new ArgumentOutOfRangeException(nameof(episode));

            ulong value = unchecked(
                baseSeed +
                ((ulong)(environment + 1) * 0x9E3779B97F4A7C15UL) +
                ((ulong)(episode + 1) * 0xD1B54A32D192ED03UL));
            value ^= value >> 30;
            value *= 0xBF58476D1CE4E5B9UL;
            value ^= value >> 27;
            value *= 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }

        private void EnsureSimulation()
        {
            if (_simulation == null)
            {
                _simulation = new NumberDropSimulation(difficulty, mergeMode);
            }
        }
    }
}
