using System;
using System.Collections.Generic;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Deterministic baseline: prioritizes the largest immediate connected merge,
    /// then lower stacks and central columns.
    /// </summary>
    public sealed class NumberDropHeuristicPolicy
    {
        private static readonly int[] RowOffsets = { 1, 0, 0, -1 };
        private static readonly int[] ColumnOffsets = { 0, -1, 1, 0 };

        public int ChooseAction(NumberDropSimulationState state, bool[] validActions)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (validActions == null) throw new ArgumentNullException(nameof(validActions));
            if (validActions.Length != state.Columns)
            {
                throw new ArgumentException("Action count must match the board columns.", nameof(validActions));
            }

            int selected = -1;
            int bestScore = int.MinValue;
            for (int column = 0; column < validActions.Length; column++)
            {
                if (!validActions[column]) continue;
                int landingRow = FindLandingRow(state, column);
                int componentSize = CountVirtualComponent(state, landingRow, column, state.Current);
                int centerDistanceTwice = Math.Abs((column * 2) - (state.Columns - 1));
                int stackHeight = state.Rows - 1 - landingRow;
                int score = (componentSize * 10000) - (stackHeight * 100) - centerDistanceTwice;
                if (score > bestScore)
                {
                    bestScore = score;
                    selected = column;
                }
            }

            return selected;
        }

        private static int FindLandingRow(NumberDropSimulationState state, int column)
        {
            for (int row = state.Rows - 1; row >= 0; row--)
            {
                TileValue ignored;
                if (!state.TryGetValue(row, column, out ignored))
                {
                    return row;
                }
            }

            return -1;
        }

        private static int CountVirtualComponent(
            NumberDropSimulationState state,
            int landingRow,
            int landingColumn,
            TileValue value)
        {
            if (landingRow < 0) return 0;
            bool[,] visited = new bool[state.Rows, state.Columns];
            Queue<BoardPosition> queue = new Queue<BoardPosition>();
            queue.Enqueue(new BoardPosition(landingRow, landingColumn));
            visited[landingRow, landingColumn] = true;
            int count = 0;

            while (queue.Count > 0)
            {
                BoardPosition current = queue.Dequeue();
                count++;
                for (int direction = 0; direction < RowOffsets.Length; direction++)
                {
                    int row = current.Row + RowOffsets[direction];
                    int column = current.Column + ColumnOffsets[direction];
                    if (row < 0 || row >= state.Rows ||
                        column < 0 || column >= state.Columns ||
                        visited[row, column])
                    {
                        continue;
                    }

                    TileValue neighbor;
                    if (state.TryGetValue(row, column, out neighbor) && neighbor == value)
                    {
                        visited[row, column] = true;
                        queue.Enqueue(new BoardPosition(row, column));
                    }
                }
            }

            return count;
        }
    }
}
