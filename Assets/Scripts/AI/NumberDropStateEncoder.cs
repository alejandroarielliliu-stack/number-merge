using System;
using System.Numerics;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Stable 44-float vector:
    /// 40 row-major board cells, current, next, generator maximum and difficulty.
    /// </summary>
    public static class NumberDropStateEncoder
    {
        public const int BoardObservationCount =
            GameRules.DefaultRows * GameRules.DefaultColumns;
        public const int CurrentIndex = BoardObservationCount;
        public const int NextIndex = CurrentIndex + 1;
        public const int MaximumUnlockedIndex = NextIndex + 1;
        public const int DifficultyIndex = MaximumUnlockedIndex + 1;
        public const int ObservationSize = DifficultyIndex + 1;
        public const float ExponentSoftCap = 16f;

        public static float[] Encode(NumberDropSimulationState state)
        {
            float[] observations = new float[ObservationSize];
            Encode(state, observations);
            return observations;
        }

        public static void Encode(NumberDropSimulationState state, float[] destination)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (state.Rows != GameRules.DefaultRows || state.Columns != GameRules.DefaultColumns)
            {
                throw new ArgumentException("The encoder requires the rules-version-one 5x8 board.", nameof(state));
            }

            if (destination.Length != ObservationSize)
            {
                throw new ArgumentException(
                    "Observation buffer must contain exactly " + ObservationSize + " values.",
                    nameof(destination));
            }

            int index = 0;
            for (int row = 0; row < state.Rows; row++)
            {
                for (int column = 0; column < state.Columns; column++)
                {
                    TileValue value;
                    destination[index++] = state.TryGetValue(row, column, out value)
                        ? EncodeTileValue(value)
                        : 0f;
                }
            }

            destination[CurrentIndex] = EncodeTileValue(state.Current);
            destination[NextIndex] = EncodeTileValue(state.Next);
            destination[MaximumUnlockedIndex] = EncodeTileValue(state.MaximumUnlocked);
            destination[DifficultyIndex] =
                state.Difficulty == GameDifficulty.Hard ? 1f : 0f;
        }

        public static float EncodeTileValue(TileValue value)
        {
            int exponent = GetBaseTwoExponent(value.Number);
            return exponent / (exponent + ExponentSoftCap);
        }

        public static int GetBaseTwoExponent(BigInteger value)
        {
            if (value < new BigInteger(2) ||
                (value & (value - BigInteger.One)) != BigInteger.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Tile values must be powers of two.");
            }

            int exponent = 0;
            while (value > BigInteger.One)
            {
                value >>= 1;
                exponent++;
            }

            return exponent;
        }
    }
}
