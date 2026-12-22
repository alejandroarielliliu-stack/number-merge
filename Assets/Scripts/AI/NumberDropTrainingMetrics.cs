using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using NumberDrop.Domain;
using Unity.MLAgents;
using UnityEngine;

namespace NumberDrop.AI
{
    [DisallowMultipleComponent]
    public sealed class NumberDropTrainingMetrics : MonoBehaviour
    {
        private readonly List<NumberDropEpisodeMetrics> _evaluationEpisodes =
            new List<NumberDropEpisodeMetrics>();
        private ulong[] _evaluationSeeds;
        private GameDifficulty _evaluationDifficulty;
        private string _evaluationOutputPath;
        private bool _quitAfterEvaluation;
        private bool _reportWritten;
        private int _smokeEpisodeTarget;

        public int CompletedEpisodes { get; private set; }
        public event Action<NumberDropEpisodeMetrics> EpisodeCompleted;

        public void ConfigureEvaluation(
            ulong[] seeds,
            GameDifficulty difficulty,
            string outputPath,
            bool quitAfterEvaluation)
        {
            _evaluationSeeds = seeds != null ? (ulong[])seeds.Clone() : throw new ArgumentNullException(nameof(seeds));
            _evaluationDifficulty = difficulty;
            _evaluationOutputPath = outputPath;
            _quitAfterEvaluation = quitAfterEvaluation;
            _evaluationEpisodes.Clear();
            _reportWritten = false;
        }

        public void ConfigureHeadlessSmoke(int episodeTarget)
        {
            if (episodeTarget <= 0) throw new ArgumentOutOfRangeException(nameof(episodeTarget));
            _smokeEpisodeTarget = episodeTarget;
        }

        public void ReportEpisode(
            int environmentIndex,
            NumberDropSimulationState finalState,
            float cumulativeReward)
        {
            if (finalState == null) throw new ArgumentNullException(nameof(finalState));
            NumberDropEpisodeMetrics record = NumberDropEpisodeMetrics.FromState(
                "trained",
                environmentIndex,
                finalState,
                cumulativeReward,
                true);
            CompletedEpisodes++;

            if (Academy.IsInitialized)
            {
                StatsRecorder stats = Academy.Instance.StatsRecorder;
                stats.Add("NumberDrop/Score", ToFiniteFloat(finalState.Score));
                stats.Add("NumberDrop/Turns", finalState.Turns);
                stats.Add(
                    "NumberDrop/MaxTileExponent",
                    NumberDropStateEncoder.GetBaseTwoExponent(
                        finalState.GetHighestTileOrDefault(new TileValue(2)).Number));
                stats.Add("NumberDrop/Reached512", record.reached512 ? 1f : 0f);
                stats.Add("NumberDrop/Reached1024", record.reached1024 ? 1f : 0f);
                stats.Add("NumberDrop/Reached2048", record.reached2048 ? 1f : 0f);
                stats.Add("NumberDrop/Reached4096", record.reached4096 ? 1f : 0f);
            }

            Action<NumberDropEpisodeMetrics> completed = EpisodeCompleted;
            if (completed != null) completed(record);

            if (_evaluationSeeds == null &&
                _smokeEpisodeTarget > 0 &&
                CompletedEpisodes >= _smokeEpisodeTarget)
            {
                Debug.Log(
                    "Number Drop headless smoke completed " +
                    CompletedEpisodes +
                    " logical episodes.");
                UnityEngine.Application.Quit(0);
                return;
            }

            if (_evaluationSeeds == null || _reportWritten) return;
            _evaluationEpisodes.Add(record);
            if (_evaluationEpisodes.Count < _evaluationSeeds.Length) return;

            WriteEvaluationReport();
        }

        private void WriteEvaluationReport()
        {
            _reportWritten = true;
            NumberDropEvaluationReport report = NumberDropEvaluator.Compare(
                _evaluationSeeds,
                _evaluationDifficulty,
                _evaluationEpisodes.ToArray());
            string path = ResolveOutputPath(_evaluationOutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            Debug.Log("Number Drop evaluation report written to: " + path);
            if (_quitAfterEvaluation)
            {
                UnityEngine.Application.Quit(0);
            }
        }

        private static string ResolveOutputPath(string configured)
        {
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return Path.GetFullPath(configured);
            }

            return Path.Combine(
                UnityEngine.Application.persistentDataPath,
                "number-drop-evaluation.json");
        }

        private static float ToFiniteFloat(BigInteger value)
        {
            double converted = (double)value;
            if (double.IsInfinity(converted) || converted > float.MaxValue)
            {
                return float.MaxValue;
            }

            return (float)converted;
        }
    }
}
