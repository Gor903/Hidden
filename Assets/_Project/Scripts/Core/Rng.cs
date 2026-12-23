namespace Hidden.Core
{
    // Own PRNG so a seed gives the same level on every runtime, not whatever System.Random does there.
    public sealed class Rng
    {
        ulong state;

        public Rng(ulong seed)
        {
            state = seed + 0x9E3779B97F4A7C15UL;
            if (state == 0) state = 1;
        }

        public ulong NextULong()
        {
            // SplitMix64
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        // Uniform in [0, maxExclusive).
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 1) return 0;
            return (int)(NextULong() % (ulong)maxExclusive);
        }

        public int Range(int minInclusive, int maxInclusive)
        {
            return minInclusive + Next(maxInclusive - minInclusive + 1);
        }

        public float Range(float min, float max)
        {
            return min + (float)NextDouble() * (max - min);
        }

        public double NextDouble()
        {
            return (NextULong() >> 11) * (1.0 / (1UL << 53));
        }

        public void Shuffle<T>(T[] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
