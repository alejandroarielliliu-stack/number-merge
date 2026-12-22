using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    [Serializable]
    public sealed class NumberDropEpisodeMetrics
    {
        public string policy;
        public string seed;
        public int environmentIndex;
        public string score;
        public int turns;
        public string maximumTile;
        public float cumulativeReward;
        public bool reached512;
        public bool reached1024;
        public bool reached2048;
        public bool reached4096;
        public bool completedByGameOver;

        public static NumberDropEpisodeMetrics FromState(
            string policyName,
            int environment,
            NumberDropSimulationState state,
            float reward,
            bool completed)
        {
            BigInteger maximum = state.GetHighestTileOrDefault(new TileValue(2)).Number;
            return new NumberDropEpisodeMetrics
            {
                policy = policyName,
                seed = state.Seed.ToString(CultureInfo.InvariantCulture),
                environmentIndex = environment,
                score = state.Score.ToString(CultureInfo.InvariantCulture),
                turns = state.Turns,
                maximumTile = maximum.ToString(CultureInfo.InvariantCulture),
                cumulativeReward = reward,
                reached512 = maximum >= new BigInteger(512),
                reached1024 = maximum >= new BigInteger(1024),
                reached2048 = maximum >= new BigInteger(2048),
                reached4096 = maximum >= new BigInteger(4096),
                completedByGameOver = completed
            };
        }
    }

    [Serializable]
    public sealed class NumberDropPolicySummary
    {
        public string policy;
        public int games;
        public int completedGames;
        public double meanScore;
        public double medianScore;
        public double scoreStandardDeviation;
        public double scorePercentile10;
        public double scorePercentile90;
        public double meanTurns;
        public double medianTurns;
        public string maximumTileAchieved;
        public double reached512Rate;
        public double reached1024Rate;
        public double reached2048Rate;
        public double reached4096Rate;
    }

    [Serializable]
    public sealed class NumberDropEvaluationReport
    {
        public string rules = "Number Drop rules v1 (5x8, adjacent merge, chains enabled)";
        public string difficulty;
        public string[] seeds;
        public NumberDropPolicySummary random;
        public NumberDropPolicySummary heuristic;
        public NumberDropPolicySummary advancedHeuristic;
        public NumberDropPolicySummary trained;
        public NumberDropEpisodeMetrics[] randomEpisodes;
        public NumberDropEpisodeMetrics[] heuristicEpisodes;
        public NumberDropEpisodeMetrics[] advancedHeuristicEpisodes;
        public NumberDropEpisodeMetrics[] trainedEpisodes;
    }

    public static class NumberDropEvaluator
    {
        public static NumberDropEvaluationReport Compare(
            ulong[] seeds,
            GameDifficulty difficulty,
            NumberDropEpisodeMetrics[] trainedEpisodes)
        {
            if (seeds == null) throw new ArgumentNullException(nameof(seeds));
            if (trainedEpisodes == null) throw new ArgumentNullException(nameof(trainedEpisodes));

            NumberDropEpisodeMetrics[] random = Evaluate(
                seeds,
                difficulty,
                "random",
                (simulation, state, valid, seed) => ChooseRandom(valid, seed));
            NumberDropHeuristicPolicy heuristicPolicy = new NumberDropHeuristicPolicy();
            NumberDropEpisodeMetrics[] heuristic = Evaluate(
                seeds,
                difficulty,
                "heuristic",
                (simulation, state, valid, seed) =>
                    heuristicPolicy.ChooseAction(state, valid));
            NumberDropAdvancedHeuristicPolicy advancedPolicy =
                new NumberDropAdvancedHeuristicPolicy();
            NumberDropEpisodeMetrics[] advancedHeuristic = Evaluate(
                seeds,
                difficulty,
                "advanced-heuristic",
                (simulation, state, valid, seed) =>
                    advancedPolicy.ChooseAction(
                        simulation.Session,
                        state,
                        valid));
            string[] serializedSeeds = new string[seeds.Length];
            for (int i = 0; i < seeds.Length; i++)
            {
                serializedSeeds[i] = seeds[i].ToString(CultureInfo.InvariantCulture);
            }

            return new NumberDropEvaluationReport
            {
                difficulty = difficulty.ToString(),
                seeds = serializedSeeds,
                random = Summarize("random", random),
                heuristic = Summarize("heuristic", heuristic),
                advancedHeuristic = Summarize(
                    "advanced-heuristic",
                    advancedHeuristic),
                trained = Summarize("trained", trainedEpisodes),
                randomEpisodes = random,
                heuristicEpisodes = heuristic,
                advancedHeuristicEpisodes = advancedHeuristic,
                trainedEpisodes = trainedEpisodes
            };
        }

        public static NumberDropEpisodeMetrics[] EvaluateRandom(
            ulong[] seeds,
            GameDifficulty difficulty)
        {
            return Evaluate(
                seeds,
                difficulty,
                "random",
                (simulation, state, valid, seed) => ChooseRandom(valid, seed));
        }

        public static NumberDropEpisodeMetrics[] EvaluateHeuristic(
            ulong[] seeds,
            GameDifficulty difficulty)
        {
            NumberDropHeuristicPolicy policy = new NumberDropHeuristicPolicy();
            return Evaluate(
                seeds,
                difficulty,
                "heuristic",
                (simulation, state, valid, seed) =>
                    policy.ChooseAction(state, valid));
        }

        public static NumberDropEpisodeMetrics[] EvaluateAdvancedHeuristic(
            ulong[] seeds,
            GameDifficulty difficulty)
        {
            NumberDropAdvancedHeuristicPolicy policy =
                new NumberDropAdvancedHeuristicPolicy();
            return Evaluate(
                seeds,
                difficulty,
                "advanced-heuristic",
                (simulation, state, valid, seed) =>
                    policy.ChooseAction(
                        simulation.Session,
                        state,
                        valid));
        }

        private static NumberDropEpisodeMetrics[] Evaluate(
            ulong[] seeds,
            GameDifficulty difficulty,
            string policyName,
            Func<
                NumberDropSimulation,
                NumberDropSimulationState,
                bool[],
                SeededRandomSource,
                int> chooseAction)
        {
            NumberDropEpisodeMetrics[] episodes = new NumberDropEpisodeMetrics[seeds.Length];
            for (int game = 0; game < seeds.Length; game++)
            {
                NumberDropSimulation simulation = new NumberDropSimulation(difficulty);
                simulation.Reset(seeds[game]);
                SeededRandomSource policyRandom = new SeededRandomSource(
                    seeds[game] ^ 0xA0761D6478BD642FUL,
                    0xE7037ED1A0B428DBUL);
                while (!simulation.IsGameOver)
                {
                    bool[] valid = simulation.GetValidActions();
                    int column = chooseAction(
                        simulation,
                        simulation.GetState(),
                        valid,
                        policyRandom);
                    if (column < 0 || column >= valid.Length || !valid[column])
                    {
                        throw new InvalidOperationException(
                            "Evaluation policy returned an invalid action before game over.");
                    }

                    simulation.PlayColumn(column);
                }

                episodes[game] = NumberDropEpisodeMetrics.FromState(
                    policyName,
                    game,
                    simulation.GetState(),
                    0f,
                    true);
            }

            return episodes;
        }

        private static int ChooseRandom(bool[] valid, SeededRandomSource random)
        {
            int count = NumberDropActionMask.CountValid(valid);
            if (count == 0) return -1;
            int selected = (int)random.NextUInt((uint)count);
            for (int i = 0; i < valid.Length; i++)
            {
                if (!valid[i]) continue;
                if (selected == 0) return i;
                selected--;
            }

            return -1;
        }

        private static NumberDropPolicySummary Summarize(
            string policy,
            NumberDropEpisodeMetrics[] episodes)
        {
            if (episodes == null) throw new ArgumentNullException(nameof(episodes));
            if (episodes.Length == 0)
            {
                return new NumberDropPolicySummary { policy = policy };
            }

            double[] scores = new double[episodes.Length];
            double[] turns = new double[episodes.Length];
            BigInteger maximumTile = BigInteger.Zero;
            int completed = 0;
            int reached512 = 0;
            int reached1024 = 0;
            int reached2048 = 0;
            int reached4096 = 0;

            for (int i = 0; i < episodes.Length; i++)
            {
                BigInteger score = BigInteger.Parse(
                    episodes[i].score,
                    CultureInfo.InvariantCulture);
                BigInteger tile = BigInteger.Parse(
                    episodes[i].maximumTile,
                    CultureInfo.InvariantCulture);
                scores[i] = (double)score;
                turns[i] = episodes[i].turns;
                if (tile > maximumTile) maximumTile = tile;
                if (episodes[i].completedByGameOver) completed++;
                if (episodes[i].reached512) reached512++;
                if (episodes[i].reached1024) reached1024++;
                if (episodes[i].reached2048) reached2048++;
                if (episodes[i].reached4096) reached4096++;
            }

            Array.Sort(scores);
            Array.Sort(turns);
            double meanScore = Mean(scores);
            return new NumberDropPolicySummary
            {
                policy = policy,
                games = episodes.Length,
                completedGames = completed,
                meanScore = meanScore,
                medianScore = Percentile(scores, 0.5),
                scoreStandardDeviation = StandardDeviation(scores, meanScore),
                scorePercentile10 = Percentile(scores, 0.1),
                scorePercentile90 = Percentile(scores, 0.9),
                meanTurns = Mean(turns),
                medianTurns = Percentile(turns, 0.5),
                maximumTileAchieved = maximumTile.ToString(CultureInfo.InvariantCulture),
                reached512Rate = (double)reached512 / episodes.Length,
                reached1024Rate = (double)reached1024 / episodes.Length,
                reached2048Rate = (double)reached2048 / episodes.Length,
                reached4096Rate = (double)reached4096 / episodes.Length
            };
        }

        private static double Mean(double[] values)
        {
            double sum = 0d;
            for (int i = 0; i < values.Length; i++) sum += values[i];
            return sum / values.Length;
        }

        private static double StandardDeviation(double[] values, double mean)
        {
            double sum = 0d;
            for (int i = 0; i < values.Length; i++)
            {
                double delta = values[i] - mean;
                sum += delta * delta;
            }

            return Math.Sqrt(sum / values.Length);
        }

        private static double Percentile(double[] sorted, double percentile)
        {
            if (sorted.Length == 1) return sorted[0];
            double position = (sorted.Length - 1) * percentile;
            int lower = (int)Math.Floor(position);
            int upper = (int)Math.Ceiling(position);
            if (lower == upper) return sorted[lower];
            double fraction = position - lower;
            return sorted[lower] + ((sorted[upper] - sorted[lower]) * fraction);
        }
    }
}
