using System;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    public sealed class NumberDropRandomPolicy
    {
        public const ulong SeedXor = 0xA0761D6478BD642FUL;
        public const ulong Stream = 0xE7037ED1A0B428DBUL;

        private SeededRandomSource _random;

        public void Reset(ulong gameSeed)
        {
            _random = new SeededRandomSource(gameSeed ^ SeedXor, Stream);
        }

        public int ChooseAction(bool[] validActions)
        {
            if (validActions == null)
                throw new ArgumentNullException(nameof(validActions));
            if (_random == null)
                throw new InvalidOperationException(
                    "Reset(gameSeed) must be called before choosing an action.");

            int count = NumberDropActionMask.CountValid(validActions);
            if (count == 0) return -1;
            int selected = (int)_random.NextUInt((uint)count);
            for (int i = 0; i < validActions.Length; i++)
            {
                if (!validActions[i]) continue;
                if (selected == 0) return i;
                selected--;
            }

            return -1;
        }
    }
}
