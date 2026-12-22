using System;
using System.Collections.Generic;
using System.Numerics;

namespace NumberDrop.Domain
{
    [Serializable]
    public readonly struct GeneratorState : IEquatable<GeneratorState>
    {
        public GeneratorState(ulong state, ulong increment)
        {
            if ((increment & 1UL) == 0UL)
            {
                throw new ArgumentException("PCG32 increment must be odd.", nameof(increment));
            }

            State = state;
            Increment = increment;
        }

        public ulong State { get; }
        public ulong Increment { get; }

        public bool Equals(GeneratorState other)
        {
            return State == other.State && Increment == other.Increment;
        }

        public override bool Equals(object obj)
        {
            return obj is GeneratorState && Equals((GeneratorState)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (State.GetHashCode() * 397) ^ Increment.GetHashCode();
            }
        }
    }

    public interface IRandomSource
    {
        uint NextUInt();
        uint NextUInt(uint exclusiveUpperBound);
        double NextUnitDouble();
        GeneratorState CaptureState();
        void RestoreState(GeneratorState state);
    }

    public sealed class PCG32
    {
        private const ulong Multiplier = 6364136223846793005UL;
        private ulong _state;
        private ulong _increment;

        public PCG32(ulong seed, ulong stream)
        {
            _state = 0UL;
            _increment = unchecked((stream << 1) | 1UL);
            NextUInt();
            _state = unchecked(_state + seed);
            NextUInt();
        }

        public PCG32(GeneratorState state)
        {
            RestoreState(state);
        }

        public uint NextUInt()
        {
            ulong oldState = _state;
            _state = unchecked(oldState * Multiplier + _increment);
            uint xorshifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
            int rotation = (int)(oldState >> 59);
            return (xorshifted >> rotation) | (xorshifted << ((-rotation) & 31));
        }

        public GeneratorState CaptureState()
        {
            return new GeneratorState(_state, _increment);
        }

        public void RestoreState(GeneratorState state)
        {
            _state = state.State;
            _increment = state.Increment;
        }
    }

    public sealed class SeededRandomSource : IRandomSource
    {
        private readonly PCG32 _generator;

        public SeededRandomSource(ulong seed, ulong stream)
        {
            _generator = new PCG32(seed, stream);
        }

        public SeededRandomSource(GeneratorState state)
        {
            _generator = new PCG32(state);
        }

        public uint NextUInt()
        {
            return _generator.NextUInt();
        }

        public uint NextUInt(uint exclusiveUpperBound)
        {
            if (exclusiveUpperBound == 0U)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));
            }

            uint threshold = unchecked((uint)(0U - exclusiveUpperBound)) % exclusiveUpperBound;
            while (true)
            {
                uint value = NextUInt();
                if (value >= threshold)
                {
                    return value % exclusiveUpperBound;
                }
            }
        }

        public double NextUnitDouble()
        {
            ulong high = NextUInt() >> 5;
            ulong low = NextUInt() >> 6;
            return ((high * 67108864.0) + low) / 9007199254740992.0;
        }

        public GeneratorState CaptureState()
        {
            return _generator.CaptureState();
        }

        public void RestoreState(GeneratorState state)
        {
            _generator.RestoreState(state);
        }
    }

    public sealed class TileGenerator
    {
        private static readonly int[] EasyWeights = { 45, 32, 16, 7 };
        private static readonly int[] NormalWeights = { 38, 30, 18, 10, 4 };
        private static readonly int[] HardWeights = { 20, 24, 22, 18, 11, 5 };

        public TileValue GetMaximumValue(TileValue historicalHighest)
        {
            return GetMaximumValue(GameDifficulty.Normal, historicalHighest);
        }

        public TileValue GetMaximumValue(GameDifficulty difficulty, TileValue historicalHighest)
        {
            BigInteger maximum;
            BigInteger unlockAt;
            switch (difficulty)
            {
                case GameDifficulty.Easy:
                    maximum = new BigInteger(16);
                    unlockAt = new BigInteger(256);
                    break;
                case GameDifficulty.Hard:
                    maximum = new BigInteger(64);
                    unlockAt = new BigInteger(256);
                    break;
                default:
                    maximum = new BigInteger(32);
                    unlockAt = new BigInteger(128);
                    break;
            }

            BigInteger growth = new BigInteger(4);

            while (historicalHighest.Number >= unlockAt)
            {
                maximum <<= 1;
                unlockAt *= growth;
                growth <<= 1;
            }

            return new TileValue(maximum);
        }

        public TileValue Generate(
            GameDifficulty difficulty,
            TileValue historicalHighest,
            IRandomSource random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            TileValue maximum = GetMaximumValue(difficulty, historicalHighest);
            int[] baseWeights;
            switch (difficulty)
            {
                case GameDifficulty.Easy:
                    baseWeights = EasyWeights;
                    break;
                case GameDifficulty.Hard:
                    baseWeights = HardWeights;
                    break;
                default:
                    baseWeights = NormalWeights;
                    break;
            }
            List<TileValue> values = new List<TileValue>();
            BigInteger value = new BigInteger(2);

            while (value <= maximum.Number)
            {
                values.Add(new TileValue(value));
                value <<= 1;
            }

            int tailLength = Math.Max(0, values.Count - baseWeights.Length);
            List<BigInteger> weights = new List<BigInteger>(values.Count);
            BigInteger total = BigInteger.Zero;
            for (int i = 0; i < values.Count; i++)
            {
                BigInteger weight;
                if (i < baseWeights.Length)
                {
                    weight = new BigInteger(baseWeights[i]) << tailLength;
                }
                else
                {
                    int halvingIndex = i - (baseWeights.Length - 1);
                    weight = new BigInteger(baseWeights[baseWeights.Length - 1]) <<
                             (tailLength - halvingIndex);
                }

                weights.Add(weight);
                total += weight;
            }

            BigInteger roll = NextBigIntegerExclusive(total, random);
            BigInteger cumulative = BigInteger.Zero;
            for (int i = 0; i < values.Count; i++)
            {
                cumulative += weights[i];
                if (roll < cumulative)
                {
                    return values[i];
                }
            }

            return values[values.Count - 1];
        }

        private static BigInteger NextBigIntegerExclusive(
            BigInteger exclusiveUpperBound,
            IRandomSource random)
        {
            if (exclusiveUpperBound <= BigInteger.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));
            }

            BigInteger maximumCandidate = exclusiveUpperBound - BigInteger.One;
            byte[] maximumBytes = maximumCandidate.ToByteArray();
            int byteCount = maximumBytes.Length;
            while (byteCount > 1 && maximumBytes[byteCount - 1] == 0)
            {
                byteCount--;
            }

            byte leading = maximumBytes[byteCount - 1];
            int leadingBits = 8;
            while (leadingBits > 1 && (leading & (1 << (leadingBits - 1))) == 0)
            {
                leadingBits--;
            }

            byte highMask = leadingBits == 8 ? (byte)255 : (byte)((1 << leadingBits) - 1);
            byte[] candidateBytes = new byte[byteCount + 1];

            while (true)
            {
                uint randomWord = 0U;
                for (int i = 0; i < byteCount; i++)
                {
                    if ((i & 3) == 0)
                    {
                        randomWord = random.NextUInt();
                    }

                    candidateBytes[i] = (byte)(randomWord >> ((i & 3) * 8));
                }

                candidateBytes[byteCount - 1] &= highMask;
                candidateBytes[byteCount] = 0;
                BigInteger candidate = new BigInteger(candidateBytes);
                if (candidate < exclusiveUpperBound)
                {
                    return candidate;
                }
            }
        }
    }
}
