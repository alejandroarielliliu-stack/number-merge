using System;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Shared five-column validity calculation for training, showcase inference,
    /// diagnostics and future dataset generation.
    /// </summary>
    public static class NumberDropActionMask
    {
        public static bool[] FromSimulation(INumberDropSimulation simulation)
        {
            if (simulation == null) throw new ArgumentNullException(nameof(simulation));
            bool[] valid = new bool[NumberDropSimulation.ActionCount];
            for (int column = 0; column < valid.Length; column++)
            {
                valid[column] = simulation.CanDrop(column);
            }

            return valid;
        }

        public static bool[] FromState(NumberDropSimulationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            bool[] valid = new bool[state.Columns];
            if (state.IsGameOver) return valid;

            for (int column = 0; column < valid.Length; column++)
            {
                TileValue ignored;
                valid[column] = !state.TryGetValue(0, column, out ignored);
            }

            return valid;
        }

        public static int CountValid(bool[] valid)
        {
            if (valid == null) throw new ArgumentNullException(nameof(valid));
            int count = 0;
            for (int i = 0; i < valid.Length; i++)
            {
                if (valid[i]) count++;
            }

            return count;
        }
    }
}
