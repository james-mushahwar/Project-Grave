using System;

namespace _Scripts.Gameplay.Architecture.Managers
{
    public sealed class SeededRandom
    {
        private readonly ulong _streamSeed;
        private ulong _state;

        public SeededRandom(int seed) : this(unchecked((ulong)(long)seed))
        {
        }

        private SeededRandom(ulong seed)
        {
            _streamSeed = seed;
            _state = seed;
        }

        // The same stable identifier always creates the same stream, regardless of earlier draws.
        public SeededRandom CreateStream(string identifier)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentException("A stream identifier is required.", nameof(identifier));
            }

            unchecked
            {
                ulong hash = _streamSeed ^ 14695981039346656037UL;
                for (int i = 0; i < identifier.Length; i++)
                {
                    hash = (hash ^ (byte)identifier[i]) * 1099511628211UL;
                    hash = (hash ^ (byte)(identifier[i] >> 8)) * 1099511628211UL;
                }

                return new SeededRandom(hash);
            }
        }

        // Minimum is inclusive; maximum is exclusive.
        public int Range(int minInclusive, int maxExclusive)
        {
            if (minInclusive > maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Maximum must not be less than minimum.");
            }

            if (minInclusive == maxExclusive)
            {
                return minInclusive;
            }

            uint range = (uint)((long)maxExclusive - minInclusive);
            uint threshold = unchecked(0U - range) % range;
            uint value;
            do
            {
                value = NextUInt();
            }
            while (value < threshold);

            return (int)(minInclusive + (long)(value % range));
        }

        // Returns a value in [0, 1).
        public float Value()
        {
            return (NextUInt() >> 8) * (1.0f / 16777216.0f);
        }

        // Floating-point rounding can include either endpoint, like Unity's float Random.Range.
        public float Range(float minInclusive, float maxInclusive)
        {
            if (float.IsNaN(minInclusive) || float.IsInfinity(minInclusive))
            {
                throw new ArgumentOutOfRangeException(nameof(minInclusive), "Minimum must be finite.");
            }
            if (float.IsNaN(maxInclusive) || float.IsInfinity(maxInclusive) || minInclusive > maxInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInclusive), "Maximum must be finite and not less than minimum.");
            }

            return (float)(minInclusive + ((double)maxInclusive - minInclusive) * Value());
        }

        private uint NextUInt()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong value = _state;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return (uint)(value ^ (value >> 31));
            }
        }
    }
}
