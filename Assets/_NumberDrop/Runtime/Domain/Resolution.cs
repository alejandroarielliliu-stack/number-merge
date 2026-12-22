using System;
using System.Collections.Generic;
using System.Numerics;

namespace NumberDrop.Domain
{
    [Serializable]
    public readonly struct TileMovement
    {
        public TileMovement(long tileId, TileValue value, BoardPosition from, BoardPosition to)
        {
            TileId = tileId;
            Value = value;
            From = from;
            To = to;
        }

        public long TileId { get; }
        public TileValue Value { get; }
        public BoardPosition From { get; }
        public BoardPosition To { get; }
    }

    [Serializable]
    public readonly struct TileSpawn
    {
        public TileSpawn(long tileId, TileValue value, BoardPosition position)
        {
            TileId = tileId;
            Value = value;
            Position = position;
        }

        public long TileId { get; }
        public TileValue Value { get; }
        public BoardPosition Position { get; }
    }

    [Serializable]
    public sealed class TileMerge
    {
        private readonly TileState[] _absorbedTiles;

        public TileMerge(
            int waveIndex,
            TileState survivorBefore,
            TileState survivorAfter,
            TileState[] absorbedTiles)
        {
            WaveIndex = waveIndex;
            SurvivorBefore = survivorBefore;
            SurvivorAfter = survivorAfter;
            _absorbedTiles = absorbedTiles == null ? new TileState[0] : (TileState[])absorbedTiles.Clone();
        }

        public int WaveIndex { get; }
        public TileState SurvivorBefore { get; }
        public TileState SurvivorAfter { get; }
        public int ComponentSize { get { return _absorbedTiles.Length + 1; } }

        public TileState[] GetAbsorbedTiles()
        {
            return (TileState[])_absorbedTiles.Clone();
        }
    }

    [Serializable]
    public sealed class MergeWave
    {
        private readonly TileMerge[] _merges;
        private readonly TileMovement[] _gravityMovements;
        private readonly long[] _survivorIds;

        public MergeWave(
            int index,
            TileMerge[] merges,
            TileMovement[] gravityMovements,
            long[] survivorIds,
            BigInteger score)
        {
            Index = index;
            _merges = merges == null ? new TileMerge[0] : (TileMerge[])merges.Clone();
            _gravityMovements = gravityMovements == null
                ? new TileMovement[0]
                : (TileMovement[])gravityMovements.Clone();
            _survivorIds = survivorIds == null ? new long[0] : (long[])survivorIds.Clone();
            Score = score;
        }

        public int Index { get; }
        public int MergeCount { get { return _merges.Length; } }
        public BigInteger Score { get; }

        public TileMerge[] GetMerges() { return (TileMerge[])_merges.Clone(); }
        public TileMovement[] GetGravityMovements() { return (TileMovement[])_gravityMovements.Clone(); }
        public long[] GetSurvivorIds() { return (long[])_survivorIds.Clone(); }
    }

    public sealed class GravityResolver
    {
        public TileMovement[] Resolve(BoardState board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            List<TileMovement> movements = new List<TileMovement>();
            for (int column = 0; column < board.Columns; column++)
            {
                int targetRow = board.Rows - 1;
                for (int row = board.Rows - 1; row >= 0; row--)
                {
                    BoardPosition from = new BoardPosition(row, column);
                    TileState tile;
                    if (!board.TryGetTile(from, out tile))
                    {
                        continue;
                    }

                    if (row != targetRow)
                    {
                        BoardPosition to = new BoardPosition(targetRow, column);
                        board.MoveTile(from, to);
                        movements.Add(new TileMovement(tile.Id, tile.Value, from, to));
                    }

                    targetRow--;
                }
            }

            return movements.ToArray();
        }
    }

    public sealed class ScoreCalculator
    {
        public BigInteger Calculate(TileValue resultValue, int waveIndex)
        {
            if (waveIndex < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(waveIndex));
            }

            return (resultValue.Number * (waveIndex + 3)) / 4;
        }
    }

    public sealed class GameOverEvaluator
    {
        public bool IsGameOver(BoardState stabilizedBoard)
        {
            if (stabilizedBoard == null)
            {
                throw new ArgumentNullException(nameof(stabilizedBoard));
            }

            return stabilizedBoard.IsFull;
        }

        public bool IsGameOver(BoardState stabilizedBoard, TileValue currentTile)
        {
            if (stabilizedBoard == null)
            {
                throw new ArgumentNullException(nameof(stabilizedBoard));
            }

            return stabilizedBoard.IsFull && !stabilizedBoard.HasAnyValidDrop(currentTile);
        }
    }

    public sealed class MergeResolver
    {
        private static readonly int[] AdjacentRowOffsets = { 1, 0, 0, -1 };
        private static readonly int[] AdjacentColumnOffsets = { 0, -1, 1, 0 };
        private static readonly int[] VerticalRowOffsets = { 1, -1 };
        private static readonly int[] VerticalColumnOffsets = { 0, 0 };

        private readonly GameRules _rules;
        private readonly GravityResolver _gravity;
        private readonly ScoreCalculator _score;

        public MergeResolver(GameRules rules, GravityResolver gravity, ScoreCalculator score)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _gravity = gravity ?? throw new ArgumentNullException(nameof(gravity));
            _score = score ?? throw new ArgumentNullException(nameof(score));
        }

        public MergeWave ResolveWave(
            BoardState board,
            int waveIndex,
            long[] preferredIds)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (waveIndex < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(waveIndex));
            }

            if (preferredIds == null)
            {
                preferredIds = new long[0];
            }

            List<MergePlan> plans = FindPlans(board, preferredIds);
            if (plans.Count == 0)
            {
                return null;
            }

            plans.Sort(ComparePlans);
            TileMerge[] merges = new TileMerge[plans.Count];
            long[] survivorIds = new long[plans.Count];
            BigInteger waveScore = BigInteger.Zero;

            for (int i = 0; i < plans.Count; i++)
            {
                MergePlan plan = plans[i];
                TileState[] absorbed = GetAbsorbedInOrder(plan.Tiles, plan.Survivor);
                TileValue resultValue = plan.Survivor.Value.MultiplyByPowerOfTwo(plan.Tiles.Count - 1);

                for (int tileIndex = 0; tileIndex < plan.Tiles.Count; tileIndex++)
                {
                    board.RemoveTile(plan.Tiles[tileIndex].Position);
                }

                TileState result = new TileState(plan.Survivor.Id, resultValue, plan.Survivor.Position);
                board.PlaceTile(result);
                merges[i] = new TileMerge(waveIndex, plan.Survivor, result, absorbed);
                survivorIds[i] = result.Id;
                waveScore += _score.Calculate(resultValue, waveIndex);
            }

            TileMovement[] movements = _gravity.Resolve(board);
            return new MergeWave(waveIndex, merges, movements, survivorIds, waveScore);
        }

        private List<MergePlan> FindPlans(BoardState board, long[] preferredIds)
        {
            bool[,] visited = new bool[board.Rows, board.Columns];
            List<MergePlan> plans = new List<MergePlan>();
            int[] rowOffsets = _rules.MergeMode == MergeMode.VerticalOnly
                ? VerticalRowOffsets
                : AdjacentRowOffsets;
            int[] columnOffsets = _rules.MergeMode == MergeMode.VerticalOnly
                ? VerticalColumnOffsets
                : AdjacentColumnOffsets;

            for (int row = 0; row < board.Rows; row++)
            {
                for (int column = 0; column < board.Columns; column++)
                {
                    if (visited[row, column])
                    {
                        continue;
                    }

                    BoardPosition start = new BoardPosition(row, column);
                    TileState startTile;
                    if (!board.TryGetTile(start, out startTile))
                    {
                        visited[row, column] = true;
                        continue;
                    }

                    List<TileState> component = new List<TileState>();
                    BoardPosition[] queue = new BoardPosition[board.Rows * board.Columns];
                    int readIndex = 0;
                    int writeIndex = 0;
                    queue[writeIndex++] = start;
                    visited[row, column] = true;

                    while (readIndex < writeIndex)
                    {
                        BoardPosition current = queue[readIndex++];
                        TileState currentTile;
                        board.TryGetTile(current, out currentTile);
                        component.Add(currentTile);

                        for (int direction = 0; direction < rowOffsets.Length; direction++)
                        {
                            BoardPosition neighbor = new BoardPosition(
                                current.Row + rowOffsets[direction],
                                current.Column + columnOffsets[direction]);
                            if (!board.IsInside(neighbor) || visited[neighbor.Row, neighbor.Column])
                            {
                                continue;
                            }

                            TileState neighborTile;
                            if (board.TryGetTile(neighbor, out neighborTile) &&
                                neighborTile.Value == startTile.Value)
                            {
                                visited[neighbor.Row, neighbor.Column] = true;
                                queue[writeIndex++] = neighbor;
                            }
                        }
                    }

                    if (component.Count >= 2)
                    {
                        TileState survivor = ChooseSurvivor(component, preferredIds);
                        int preferredRank = GetPreferredRank(component, preferredIds);
                        BoardPosition minimum = GetMinimumPosition(component);
                        plans.Add(new MergePlan(component, survivor, preferredRank, minimum));
                    }
                }
            }

            return plans;
        }

        private static TileState ChooseSurvivor(List<TileState> component, long[] preferredIds)
        {
            for (int preferredIndex = 0; preferredIndex < preferredIds.Length; preferredIndex++)
            {
                for (int tileIndex = 0; tileIndex < component.Count; tileIndex++)
                {
                    if (component[tileIndex].Id == preferredIds[preferredIndex])
                    {
                        return component[tileIndex];
                    }
                }
            }

            int columnSum = 0;
            for (int i = 0; i < component.Count; i++)
            {
                columnSum += component[i].Position.Column;
            }

            TileState best = component[0];
            for (int i = 1; i < component.Count; i++)
            {
                TileState candidate = component[i];
                if (IsBetterFallback(candidate, best, columnSum, component.Count))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private static bool IsBetterFallback(
            TileState candidate,
            TileState current,
            int columnSum,
            int componentCount)
        {
            if (candidate.Position.Row != current.Position.Row)
            {
                return candidate.Position.Row > current.Position.Row;
            }

            int candidateDistance = Math.Abs(candidate.Position.Column * componentCount - columnSum);
            int currentDistance = Math.Abs(current.Position.Column * componentCount - columnSum);
            if (candidateDistance != currentDistance)
            {
                return candidateDistance < currentDistance;
            }

            if (candidate.Position.Column != current.Position.Column)
            {
                return candidate.Position.Column < current.Position.Column;
            }

            return candidate.Id < current.Id;
        }

        private static int GetPreferredRank(List<TileState> component, long[] preferredIds)
        {
            for (int preferredIndex = 0; preferredIndex < preferredIds.Length; preferredIndex++)
            {
                for (int tileIndex = 0; tileIndex < component.Count; tileIndex++)
                {
                    if (component[tileIndex].Id == preferredIds[preferredIndex])
                    {
                        return preferredIndex;
                    }
                }
            }

            return int.MaxValue;
        }

        private static BoardPosition GetMinimumPosition(List<TileState> component)
        {
            BoardPosition minimum = component[0].Position;
            for (int i = 1; i < component.Count; i++)
            {
                if (component[i].Position.CompareTo(minimum) < 0)
                {
                    minimum = component[i].Position;
                }
            }

            return minimum;
        }

        private static int ComparePlans(MergePlan left, MergePlan right)
        {
            bool leftPreferred = left.PreferredRank != int.MaxValue;
            bool rightPreferred = right.PreferredRank != int.MaxValue;
            if (leftPreferred && rightPreferred)
            {
                return left.PreferredRank.CompareTo(right.PreferredRank);
            }

            if (leftPreferred != rightPreferred)
            {
                return leftPreferred ? -1 : 1;
            }

            return left.MinimumPosition.CompareTo(right.MinimumPosition);
        }

        private static TileState[] GetAbsorbedInOrder(List<TileState> component, TileState survivor)
        {
            List<TileState> absorbed = new List<TileState>(component.Count - 1);
            for (int i = 0; i < component.Count; i++)
            {
                if (component[i].Id != survivor.Id)
                {
                    absorbed.Add(component[i]);
                }
            }

            absorbed.Sort((left, right) => CompareAbsorbed(left, right, survivor.Position));
            return absorbed.ToArray();
        }

        private static int CompareAbsorbed(TileState left, TileState right, BoardPosition survivor)
        {
            int leftDirect = GetDirectPriority(left.Position, survivor);
            int rightDirect = GetDirectPriority(right.Position, survivor);
            if (leftDirect != rightDirect)
            {
                return leftDirect.CompareTo(rightDirect);
            }

            int leftDistance = Manhattan(left.Position, survivor);
            int rightDistance = Manhattan(right.Position, survivor);
            if (leftDistance != rightDistance)
            {
                return leftDistance.CompareTo(rightDistance);
            }

            int positionComparison = left.Position.CompareTo(right.Position);
            return positionComparison != 0 ? positionComparison : left.Id.CompareTo(right.Id);
        }

        private static int GetDirectPriority(BoardPosition position, BoardPosition survivor)
        {
            int rowDelta = position.Row - survivor.Row;
            int columnDelta = position.Column - survivor.Column;
            if (rowDelta == 1 && columnDelta == 0) return 0;
            if (rowDelta == 0 && columnDelta == -1) return 1;
            if (rowDelta == 0 && columnDelta == 1) return 2;
            if (rowDelta == -1 && columnDelta == 0) return 3;
            return 4;
        }

        private static int Manhattan(BoardPosition left, BoardPosition right)
        {
            return Math.Abs(left.Row - right.Row) + Math.Abs(left.Column - right.Column);
        }

        private sealed class MergePlan
        {
            public MergePlan(
                List<TileState> tiles,
                TileState survivor,
                int preferredRank,
                BoardPosition minimumPosition)
            {
                Tiles = tiles;
                Survivor = survivor;
                PreferredRank = preferredRank;
                MinimumPosition = minimumPosition;
            }

            public List<TileState> Tiles { get; }
            public TileState Survivor { get; }
            public int PreferredRank { get; }
            public BoardPosition MinimumPosition { get; }
        }
    }
}
