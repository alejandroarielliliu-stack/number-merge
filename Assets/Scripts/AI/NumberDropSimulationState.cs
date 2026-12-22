using System;
using System.Numerics;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Immutable, presentation-free state exposed to policies and encoders.
    /// Cells are stored in row-major order: top-to-bottom, then left-to-right.
    /// </summary>
    public sealed class NumberDropSimulationState
    {
        private readonly TileValue?[] _cells;

        public NumberDropSimulationState(
            int rows,
            int columns,
            TileValue?[] cells,
            TileValue current,
            TileValue next,
            TileValue maximumUnlocked,
            GameDifficulty difficulty,
            BigInteger score,
            int turns,
            bool isGameOver,
            ulong seed)
        {
            if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (cells.Length != rows * columns)
            {
                throw new ArgumentException("Cell count must match rows multiplied by columns.", nameof(cells));
            }

            if (score < BigInteger.Zero) throw new ArgumentOutOfRangeException(nameof(score));
            if (turns < 0) throw new ArgumentOutOfRangeException(nameof(turns));

            Rows = rows;
            Columns = columns;
            _cells = (TileValue?[])cells.Clone();
            Current = current;
            Next = next;
            MaximumUnlocked = maximumUnlocked;
            Difficulty = difficulty;
            Score = score;
            Turns = turns;
            IsGameOver = isGameOver;
            Seed = seed;
        }

        public int Rows { get; }
        public int Columns { get; }
        public TileValue Current { get; }
        public TileValue Next { get; }
        public TileValue MaximumUnlocked { get; }
        public GameDifficulty Difficulty { get; }
        public BigInteger Score { get; }
        public int Turns { get; }
        public bool IsGameOver { get; }
        public ulong Seed { get; }

        public bool TryGetValue(int row, int column, out TileValue value)
        {
            if (row < 0 || row >= Rows || column < 0 || column >= Columns)
            {
                value = default(TileValue);
                return false;
            }

            TileValue? candidate = _cells[(row * Columns) + column];
            if (candidate.HasValue)
            {
                value = candidate.Value;
                return true;
            }

            value = default(TileValue);
            return false;
        }

        public TileValue?[] GetCellsRowMajor()
        {
            return (TileValue?[])_cells.Clone();
        }

        public TileValue GetHighestTileOrDefault(TileValue fallback)
        {
            BigInteger highest = BigInteger.Zero;
            for (int i = 0; i < _cells.Length; i++)
            {
                if (_cells[i].HasValue && _cells[i].Value.Number > highest)
                {
                    highest = _cells[i].Value.Number;
                }
            }

            return highest > BigInteger.Zero ? new TileValue(highest) : fallback;
        }
    }
}
