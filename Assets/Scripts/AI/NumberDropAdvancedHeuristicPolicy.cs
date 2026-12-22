using System;
using System.Numerics;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Result of the deterministic two-ply search used by the advanced heuristic.
    /// Invalid columns keep a value of negative infinity.
    /// </summary>
    public sealed class NumberDropAdvancedHeuristicDecision
    {
        public int Action { get; internal set; }
        public double[] ActionValues { get; internal set; }
        public int EvaluatedTransitions { get; internal set; }
    }

    /// <summary>
    /// Strong, deterministic and information-safe heuristic.
    ///
    /// Every candidate uses the authoritative GameSession.Drop() implementation.
    /// The first ply uses Current and the second ply uses the already-visible Next
    /// tile. Drop() also generates a later tile inside each analysis fork; this
    /// policy deliberately never reads that value, so it cannot see hidden RNG.
    /// </summary>
    public sealed class NumberDropAdvancedHeuristicPolicy
    {
        private const double TerminalPenalty = 1000000000d;
        private const double EmptyCellWeight = 1000000d;
        private const double LegalColumnWeight = 220000d;
        private const double MaximumHeightWeight = 50000d;
        private const double SquaredHeightWeight = 5500d;
        private const double HeightRangeWeight = 14000d;
        private const double RoughnessWeight = 4500d;
        private const double NearTopWeight = 90000d;
        private const double ImmediateScoreWeight = 24d;
        private const double SecondScoreDiscount = 0.985d;
        private const double MergeWaveWeight = 18000d;
        private const double BottomValueWeight = 180d;
        private const double IsolationWeight = 9000d;
        private const double TieTolerance = 0.000001d;

        public int ChooseAction(
            GameSession session,
            NumberDropSimulationState state,
            bool[] validActions)
        {
            return Decide(session, state, validActions).Action;
        }

        public NumberDropAdvancedHeuristicDecision Decide(
            GameSession session,
            NumberDropSimulationState state,
            bool[] validActions)
        {
            ValidateInputs(session, state, validActions);

            double[] values = new double[validActions.Length];
            for (int i = 0; i < values.Length; i++)
                values[i] = double.NegativeInfinity;

            int selected = -1;
            double bestValue = double.NegativeInfinity;
            int transitions = 0;

            for (int firstColumn = 0;
                 firstColumn < validActions.Length;
                 firstColumn++)
            {
                if (!validActions[firstColumn]) continue;

                GameSession afterFirst = session.ForkForAnalysis();
                TurnResult first = afterFirst.Drop(firstColumn);
                transitions++;
                if (!first.Accepted)
                {
                    throw new InvalidOperationException(
                        "An action marked valid was rejected by GameSession.Drop().");
                }

                double candidate;
                if (first.GameOver)
                {
                    candidate = ScoreToDouble(first.ScoreGained) *
                                ImmediateScoreWeight - TerminalPenalty;
                }
                else
                {
                    candidate = EvaluateBestSecondPly(
                        afterFirst,
                        first,
                        ref transitions);
                }

                values[firstColumn] = candidate;
                if (IsBetter(candidate, firstColumn, bestValue, selected, state.Columns))
                {
                    bestValue = candidate;
                    selected = firstColumn;
                }
            }

            if (selected < 0)
            {
                throw new InvalidOperationException(
                    "The advanced heuristic cannot choose from an empty action mask.");
            }

            return new NumberDropAdvancedHeuristicDecision
            {
                Action = selected,
                ActionValues = values,
                EvaluatedTransitions = transitions
            };
        }

        private static double EvaluateBestSecondPly(
            GameSession afterFirst,
            TurnResult first,
            ref int transitions)
        {
            int bestSecondColumn = -1;
            double bestSecondValue = double.NegativeInfinity;

            for (int secondColumn = 0;
                 secondColumn < afterFirst.Board.Columns;
                 secondColumn++)
            {
                BoardPosition ignored;
                if (!afterFirst.Board.TryGetLandingPosition(
                    secondColumn,
                    out ignored))
                {
                    continue;
                }

                GameSession afterSecond = afterFirst.ForkForAnalysis();
                TurnResult second = afterSecond.Drop(secondColumn);
                transitions++;
                if (!second.Accepted)
                {
                    throw new InvalidOperationException(
                        "A legal second-ply action was rejected by GameSession.Drop().");
                }

                double value = EvaluateSequence(first, second, afterSecond.Board);
                if (IsBetter(
                    value,
                    secondColumn,
                    bestSecondValue,
                    bestSecondColumn,
                    afterFirst.Board.Columns))
                {
                    bestSecondValue = value;
                    bestSecondColumn = secondColumn;
                }
            }

            if (bestSecondColumn < 0)
            {
                return ScoreToDouble(first.ScoreGained) * ImmediateScoreWeight -
                       TerminalPenalty;
            }

            return bestSecondValue;
        }

        private static double EvaluateSequence(
            TurnResult first,
            TurnResult second,
            BoardState board)
        {
            int[] heights = GetColumnHeights(board);
            int legalColumns = 0;
            int maximumHeight = 0;
            int minimumHeight = board.Rows;
            int squaredHeight = 0;
            int roughness = 0;
            int nearTop = 0;

            for (int column = 0; column < heights.Length; column++)
            {
                int height = heights[column];
                if (height < board.Rows) legalColumns++;
                if (height > maximumHeight) maximumHeight = height;
                if (height < minimumHeight) minimumHeight = height;
                squaredHeight += height * height;
                if (height >= board.Rows - 1) nearTop++;
                if (column > 0)
                    roughness += Math.Abs(height - heights[column - 1]);
            }

            int empty = (board.Rows * board.Columns) - board.Count;
            int range = maximumHeight - minimumHeight;
            double score = ScoreToDouble(first.ScoreGained) * ImmediateScoreWeight;
            score += ScoreToDouble(second.ScoreGained) *
                     ImmediateScoreWeight * SecondScoreDiscount;
            score += (first.WaveCount + second.WaveCount) * MergeWaveWeight;
            score += empty * EmptyCellWeight;
            score += legalColumns * LegalColumnWeight;
            score -= maximumHeight * MaximumHeightWeight;
            score -= squaredHeight * SquaredHeightWeight;
            score -= range * HeightRangeWeight;
            score -= roughness * RoughnessWeight;
            score -= nearTop * NearTopWeight;
            score += EvaluateTilePlacement(board);
            if (second.GameOver) score -= TerminalPenalty;
            return score;
        }

        private static double EvaluateTilePlacement(BoardState board)
        {
            TileState[] tiles = board.GetTilesRowMajor();
            double value = 0d;
            for (int i = 0; i < tiles.Length; i++)
            {
                TileState tile = tiles[i];
                int exponent = GetExponent(tile.Value.Number);
                int depthFromTop = tile.Position.Row + 1;
                value += exponent * exponent * depthFromTop * BottomValueWeight;

                if (exponent < 6) continue;
                bool supported = false;
                for (int j = 0; j < tiles.Length; j++)
                {
                    if (i == j) continue;
                    TileState other = tiles[j];
                    int distance = Math.Abs(
                        tile.Position.Row - other.Position.Row) +
                        Math.Abs(tile.Position.Column - other.Position.Column);
                    if (distance > 2) continue;
                    int otherExponent = GetExponent(other.Value.Number);
                    if (Math.Abs(exponent - otherExponent) <= 1)
                    {
                        supported = true;
                        break;
                    }
                }

                if (!supported) value -= exponent * IsolationWeight;
            }

            return value;
        }

        private static int[] GetColumnHeights(BoardState board)
        {
            int[] heights = new int[board.Columns];
            TileState[] tiles = board.GetTilesRowMajor();
            for (int i = 0; i < tiles.Length; i++)
                heights[tiles[i].Position.Column]++;
            return heights;
        }

        private static int GetExponent(BigInteger value)
        {
            int exponent = 0;
            while (value > BigInteger.One)
            {
                value >>= 1;
                exponent++;
            }

            return exponent;
        }

        private static bool IsBetter(
            double candidate,
            int candidateColumn,
            double best,
            int bestColumn,
            int columnCount)
        {
            if (candidate > best + TieTolerance) return true;
            if (candidate < best - TieTolerance) return false;
            if (bestColumn < 0) return true;

            int candidateCenterDistance = Math.Abs(
                (candidateColumn * 2) - (columnCount - 1));
            int bestCenterDistance = Math.Abs(
                (bestColumn * 2) - (columnCount - 1));
            if (candidateCenterDistance != bestCenterDistance)
                return candidateCenterDistance < bestCenterDistance;
            return candidateColumn < bestColumn;
        }

        private static double ScoreToDouble(BigInteger score)
        {
            if (score <= BigInteger.Zero) return 0d;
            if (score > new BigInteger(double.MaxValue)) return double.MaxValue;
            return (double)score;
        }

        private static void ValidateInputs(
            GameSession session,
            NumberDropSimulationState state,
            bool[] validActions)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (validActions == null) throw new ArgumentNullException(nameof(validActions));
            if (state.Rows != session.Board.Rows ||
                state.Columns != session.Board.Columns ||
                validActions.Length != state.Columns)
            {
                throw new ArgumentException(
                    "Session, state and action-mask dimensions must match.");
            }

            if (session.Rules.MergeMode != MergeMode.Adjacent ||
                !session.Rules.AllowChainMerges)
            {
                throw new NotSupportedException(
                    "The advanced heuristic is validated only for adjacent chain merges.");
            }

            if (session.IsGameOver || NumberDropActionMask.CountValid(validActions) == 0)
            {
                throw new InvalidOperationException(
                    "A terminal state has no heuristic action.");
            }

            if (session.Current != state.Current || session.Next != state.Next)
            {
                throw new ArgumentException(
                    "The supplied state does not describe the supplied GameSession.");
            }
        }
    }
}
