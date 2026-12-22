using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    public sealed class NumberDropCounterfactualAnalysis
    {
        public int HeuristicAction { get; internal set; }
        public int BestImmediateScoreAction { get; internal set; }
        public int SafestAction { get; internal set; }
        public int BestCascadeAction { get; internal set; }
        public string ImmediateScoresByAction { get; internal set; }
        public string WavesByAction { get; internal set; }
        public string LegalColumnsAfterByAction { get; internal set; }
        public string MaximumHeightsAfterByAction { get; internal set; }
        public string HeightRangesAfterByAction { get; internal set; }
    }

    public static class NumberDropCounterfactualAnalyzer
    {
        public static NumberDropCounterfactualAnalysis Analyze(
            GameSession session,
            NumberDropSimulationState state,
            bool[] validActions)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (validActions == null) throw new ArgumentNullException(nameof(validActions));
            if (validActions.Length != state.Columns)
            {
                throw new ArgumentException(
                    "Action count must match the state columns.",
                    nameof(validActions));
            }

            string[] scores = CreateUnavailableValues(validActions.Length);
            string[] waves = CreateUnavailableValues(validActions.Length);
            string[] legalAfter = CreateUnavailableValues(validActions.Length);
            string[] maximumHeights = CreateUnavailableValues(validActions.Length);
            string[] heightRanges = CreateUnavailableValues(validActions.Length);
            int bestScoreAction = -1;
            BigInteger bestScore = new BigInteger(-1);
            int bestCascadeAction = -1;
            int bestWaves = -1;
            int safestAction = -1;
            int safestLegal = -1;
            int safestMaximumHeight = int.MaxValue;
            int safestRange = int.MaxValue;
            int safestEmpty = -1;
            BigInteger safestScore = new BigInteger(-1);

            for (int column = 0; column < validActions.Length; column++)
            {
                if (!validActions[column]) continue;
                GameSession fork = session.ForkForAnalysis();
                TurnResult result = fork.Drop(column);
                NumberDropSimulationState after =
                    NumberDropStateCapture.FromSession(
                        fork,
                        state.Turns + 1,
                        state.Seed);
                bool[] validAfter = NumberDropActionMask.FromState(after);
                int[] heights = NumberDropBoardDiagnostics.GetColumnHeights(after);
                int legalCount = NumberDropActionMask.CountValid(validAfter);
                int maximumHeight = NumberDropBoardDiagnostics.GetMaximum(heights);
                int range = maximumHeight -
                    NumberDropBoardDiagnostics.GetMinimum(heights);
                int empty = NumberDropBoardDiagnostics.CountEmpty(after);

                scores[column] = result.ScoreGained.ToString(
                    CultureInfo.InvariantCulture);
                waves[column] = result.WaveCount.ToString(
                    CultureInfo.InvariantCulture);
                legalAfter[column] = legalCount.ToString(
                    CultureInfo.InvariantCulture);
                maximumHeights[column] = maximumHeight.ToString(
                    CultureInfo.InvariantCulture);
                heightRanges[column] = range.ToString(
                    CultureInfo.InvariantCulture);

                if (result.ScoreGained > bestScore)
                {
                    bestScore = result.ScoreGained;
                    bestScoreAction = column;
                }

                if (result.WaveCount > bestWaves)
                {
                    bestWaves = result.WaveCount;
                    bestCascadeAction = column;
                }

                if (IsSafer(
                    legalCount,
                    maximumHeight,
                    range,
                    empty,
                    result.ScoreGained,
                    column,
                    safestLegal,
                    safestMaximumHeight,
                    safestRange,
                    safestEmpty,
                    safestScore,
                    safestAction))
                {
                    safestAction = column;
                    safestLegal = legalCount;
                    safestMaximumHeight = maximumHeight;
                    safestRange = range;
                    safestEmpty = empty;
                    safestScore = result.ScoreGained;
                }
            }

            return new NumberDropCounterfactualAnalysis
            {
                HeuristicAction = new NumberDropHeuristicPolicy().ChooseAction(
                    state,
                    validActions),
                BestImmediateScoreAction = bestScoreAction,
                SafestAction = safestAction,
                BestCascadeAction = bestCascadeAction,
                ImmediateScoresByAction = string.Join("|", scores),
                WavesByAction = string.Join("|", waves),
                LegalColumnsAfterByAction = string.Join("|", legalAfter),
                MaximumHeightsAfterByAction = string.Join("|", maximumHeights),
                HeightRangesAfterByAction = string.Join("|", heightRanges)
            };
        }

        private static bool IsSafer(
            int legal,
            int maximumHeight,
            int range,
            int empty,
            BigInteger score,
            int action,
            int bestLegal,
            int bestMaximumHeight,
            int bestRange,
            int bestEmpty,
            BigInteger bestScore,
            int bestAction)
        {
            if (legal != bestLegal) return legal > bestLegal;
            if (maximumHeight != bestMaximumHeight)
                return maximumHeight < bestMaximumHeight;
            if (range != bestRange) return range < bestRange;
            if (empty != bestEmpty) return empty > bestEmpty;
            if (score != bestScore) return score > bestScore;
            return bestAction < 0 || action < bestAction;
        }

        private static string[] CreateUnavailableValues(int count)
        {
            string[] values = new string[count];
            for (int i = 0; i < values.Length; i++) values[i] = "-";
            return values;
        }
    }

    public static class NumberDropBoardDiagnostics
    {
        public static int[] GetColumnHeights(NumberDropSimulationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            int[] heights = new int[state.Columns];
            for (int column = 0; column < state.Columns; column++)
            {
                int occupied = 0;
                for (int row = 0; row < state.Rows; row++)
                {
                    TileValue ignored;
                    if (state.TryGetValue(row, column, out ignored)) occupied++;
                }

                heights[column] = occupied;
            }

            return heights;
        }

        public static int CountEmpty(NumberDropSimulationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            int empty = 0;
            for (int row = 0; row < state.Rows; row++)
            {
                for (int column = 0; column < state.Columns; column++)
                {
                    TileValue ignored;
                    if (!state.TryGetValue(row, column, out ignored)) empty++;
                }
            }

            return empty;
        }

        public static int GetMaximum(int[] values)
        {
            if (values == null || values.Length == 0)
                throw new ArgumentException("At least one value is required.", nameof(values));
            int maximum = values[0];
            for (int i = 1; i < values.Length; i++)
                if (values[i] > maximum) maximum = values[i];
            return maximum;
        }

        public static int GetMinimum(int[] values)
        {
            if (values == null || values.Length == 0)
                throw new ArgumentException("At least one value is required.", nameof(values));
            int minimum = values[0];
            for (int i = 1; i < values.Length; i++)
                if (values[i] < minimum) minimum = values[i];
            return minimum;
        }

        public static string SerializeBoard(NumberDropSimulationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            TileValue?[] cells = state.GetCellsRowMajor();
            string[] values = new string[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                values[i] = cells[i].HasValue
                    ? cells[i].Value.Number.ToString(CultureInfo.InvariantCulture)
                    : "0";
            }

            return string.Join("|", values);
        }

        public static string SerializeMask(bool[] valid)
        {
            if (valid == null) throw new ArgumentNullException(nameof(valid));
            string[] values = new string[valid.Length];
            for (int i = 0; i < valid.Length; i++)
                values[i] = valid[i] ? "1" : "0";
            return string.Join("|", values);
        }

        public static string SerializeIntegers(int[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            string[] serialized = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
                serialized[i] = values[i].ToString(CultureInfo.InvariantCulture);
            return string.Join("|", serialized);
        }
    }

    public sealed class NumberDropTurnTrace
    {
        public string Policy { get; set; }
        public string Model { get; set; }
        public string Seed { get; set; }
        public int Turn { get; set; }
        public string BoardBefore { get; set; }
        public string CurrentBlock { get; set; }
        public string NextBlock { get; set; }
        public string ValidColumns { get; set; }
        public int Action { get; set; }
        public int HeuristicAction { get; set; }
        public int BestImmediateScoreAction { get; set; }
        public int SafestAction { get; set; }
        public int BestCascadeAction { get; set; }
        public string ImmediateScoresByAction { get; set; }
        public string WavesByAction { get; set; }
        public string LegalColumnsAfterByAction { get; set; }
        public string MaximumHeightsAfterByAction { get; set; }
        public string HeightRangesAfterByAction { get; set; }
        public string ScoreGained { get; set; }
        public int MergeWaves { get; set; }
        public int Cascades { get; set; }
        public string BoardAfter { get; set; }
        public string ScoreTotal { get; set; }
        public string MaximumBlock { get; set; }
        public bool GameOver { get; set; }
        public string ColumnHeightsBefore { get; set; }
        public string ColumnHeightsAfter { get; set; }
        public int EmptySpacesBefore { get; set; }
        public int EmptySpacesAfter { get; set; }
        public int ValidColumnCountAfter { get; set; }
        public double DecisionMilliseconds { get; set; }
        public double CumulativeReward { get; set; }
        public string ActionDistribution { get; set; }
        public int MirroredAction { get; set; } = -1;
        public int ReflectedBackAction { get; set; } = -1;
        public bool? MirrorActionMatches { get; set; }

        public static NumberDropTurnTrace Create(
            string policy,
            string model,
            NumberDropSimulationState before,
            bool[] valid,
            int action,
            NumberDropCounterfactualAnalysis analysis,
            TurnResult result,
            NumberDropSimulationState after,
            double decisionMilliseconds,
            double cumulativeReward,
            string actionDistribution,
            int mirroredAction = -1)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (valid == null) throw new ArgumentNullException(nameof(valid));
            if (analysis == null) throw new ArgumentNullException(nameof(analysis));
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (after == null) throw new ArgumentNullException(nameof(after));

            return new NumberDropTurnTrace
            {
                Policy = policy,
                Model = model,
                Seed = before.Seed.ToString(CultureInfo.InvariantCulture),
                Turn = after.Turns,
                BoardBefore = NumberDropBoardDiagnostics.SerializeBoard(before),
                CurrentBlock = before.Current.Number.ToString(CultureInfo.InvariantCulture),
                NextBlock = before.Next.Number.ToString(CultureInfo.InvariantCulture),
                ValidColumns = NumberDropBoardDiagnostics.SerializeMask(valid),
                Action = action,
                HeuristicAction = analysis.HeuristicAction,
                BestImmediateScoreAction = analysis.BestImmediateScoreAction,
                SafestAction = analysis.SafestAction,
                BestCascadeAction = analysis.BestCascadeAction,
                ImmediateScoresByAction = analysis.ImmediateScoresByAction,
                WavesByAction = analysis.WavesByAction,
                LegalColumnsAfterByAction = analysis.LegalColumnsAfterByAction,
                MaximumHeightsAfterByAction = analysis.MaximumHeightsAfterByAction,
                HeightRangesAfterByAction = analysis.HeightRangesAfterByAction,
                ScoreGained = result.ScoreGained.ToString(CultureInfo.InvariantCulture),
                MergeWaves = result.WaveCount,
                Cascades = Math.Max(0, result.WaveCount - 1),
                BoardAfter = NumberDropBoardDiagnostics.SerializeBoard(after),
                ScoreTotal = after.Score.ToString(CultureInfo.InvariantCulture),
                MaximumBlock = after.GetHighestTileOrDefault(
                    new TileValue(2)).Number.ToString(CultureInfo.InvariantCulture),
                GameOver = after.IsGameOver,
                ColumnHeightsBefore = NumberDropBoardDiagnostics.SerializeIntegers(
                    NumberDropBoardDiagnostics.GetColumnHeights(before)),
                ColumnHeightsAfter = NumberDropBoardDiagnostics.SerializeIntegers(
                    NumberDropBoardDiagnostics.GetColumnHeights(after)),
                EmptySpacesBefore = NumberDropBoardDiagnostics.CountEmpty(before),
                EmptySpacesAfter = NumberDropBoardDiagnostics.CountEmpty(after),
                ValidColumnCountAfter = NumberDropActionMask.CountValid(
                    NumberDropActionMask.FromState(after)),
                DecisionMilliseconds = decisionMilliseconds,
                CumulativeReward = cumulativeReward,
                ActionDistribution = actionDistribution ?? string.Empty,
                MirroredAction = mirroredAction,
                ReflectedBackAction = mirroredAction < 0
                    ? -1
                    : NumberDropStateReflection.ReflectAction(
                        mirroredAction,
                        before.Columns),
                MirrorActionMatches = mirroredAction < 0
                    ? (bool?)null
                    : NumberDropStateReflection.ReflectAction(
                        mirroredAction,
                        before.Columns) == action
            };
        }
    }

    public sealed class NumberDropTurnTraceCsvWriter : IDisposable
    {
        private static readonly string[] Header =
        {
            "policy", "model", "seed", "turn", "board_before", "current_block",
            "next_block", "valid_columns", "action", "heuristic_action",
            "best_immediate_score_action", "safest_action", "best_cascade_action",
            "immediate_scores_by_action", "waves_by_action",
            "legal_columns_after_by_action", "maximum_heights_after_by_action",
            "height_ranges_after_by_action", "score_gained", "merge_waves",
            "cascades", "board_after", "score_total", "maximum_block", "game_over",
            "column_heights_before", "column_heights_after", "empty_spaces_before",
            "empty_spaces_after", "valid_column_count_after",
            "decision_milliseconds", "cumulative_reward", "action_distribution",
            "mirrored_action", "reflected_back_action", "mirror_action_matches"
        };

        private readonly StreamWriter _writer;

        public NumberDropTurnTraceCsvWriter(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A CSV output path is required.", nameof(path));
            string absolute = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(absolute);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            _writer = new StreamWriter(
                new FileStream(
                    absolute,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.Read),
                new UTF8Encoding(false));
            _writer.WriteLine(string.Join(",", Header));
            _writer.Flush();
        }

        public void Write(NumberDropTurnTrace trace)
        {
            if (trace == null) throw new ArgumentNullException(nameof(trace));
            object[] values =
            {
                trace.Policy, trace.Model, trace.Seed, trace.Turn,
                trace.BoardBefore, trace.CurrentBlock, trace.NextBlock,
                trace.ValidColumns, trace.Action, trace.HeuristicAction,
                trace.BestImmediateScoreAction, trace.SafestAction,
                trace.BestCascadeAction, trace.ImmediateScoresByAction,
                trace.WavesByAction, trace.LegalColumnsAfterByAction,
                trace.MaximumHeightsAfterByAction, trace.HeightRangesAfterByAction,
                trace.ScoreGained, trace.MergeWaves, trace.Cascades,
                trace.BoardAfter, trace.ScoreTotal, trace.MaximumBlock,
                trace.GameOver, trace.ColumnHeightsBefore,
                trace.ColumnHeightsAfter, trace.EmptySpacesBefore,
                trace.EmptySpacesAfter, trace.ValidColumnCountAfter,
                trace.DecisionMilliseconds, trace.CumulativeReward,
                trace.ActionDistribution, trace.MirroredAction,
                trace.ReflectedBackAction,
                trace.MirrorActionMatches.HasValue
                    ? trace.MirrorActionMatches.Value.ToString()
                    : string.Empty
            };
            string[] serialized = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                serialized[i] = Escape(Convert.ToString(
                    values[i],
                    CultureInfo.InvariantCulture));
            }

            _writer.WriteLine(string.Join(",", serialized));
            _writer.Flush();
        }

        public void Dispose()
        {
            _writer.Dispose();
        }

        private static string Escape(string value)
        {
            value = value ?? string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
