using System;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    public static class NumberDropStateReflection
    {
        public static int ReflectAction(int action, int columns = GameRules.DefaultColumns)
        {
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            if (action < 0 || action >= columns)
            {
                throw new ArgumentOutOfRangeException(nameof(action));
            }

            return columns - 1 - action;
        }

        public static bool[] ReflectMask(bool[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            bool[] reflected = new bool[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                reflected[ReflectAction(i, source.Length)] = source[i];
            }

            return reflected;
        }

        public static NumberDropSimulationState Reflect(
            NumberDropSimulationState source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            TileValue?[] cells = new TileValue?[source.Rows * source.Columns];
            for (int row = 0; row < source.Rows; row++)
            {
                for (int column = 0; column < source.Columns; column++)
                {
                    TileValue value;
                    if (source.TryGetValue(row, column, out value))
                    {
                        int reflectedColumn = ReflectAction(column, source.Columns);
                        cells[(row * source.Columns) + reflectedColumn] = value;
                    }
                }
            }

            return new NumberDropSimulationState(
                source.Rows,
                source.Columns,
                cells,
                source.Current,
                source.Next,
                source.MaximumUnlocked,
                source.Difficulty,
                source.Score,
                source.Turns,
                source.IsGameOver,
                source.Seed);
        }
    }
}
