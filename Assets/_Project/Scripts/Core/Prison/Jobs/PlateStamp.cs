using System;

namespace Hidden.Core
{
    // The workshop: number plates lie about and are stamped from the lowest number to the highest.
    public sealed class PlateStamp : JobTask
    {
        const int LowestNumber = 100;
        const int HighestNumber = 999;

        readonly int[] numbers;
        readonly bool[] stamped;

        public override int Total => numbers.Length;
        // The number stamped last, or 0 before the first.
        public int Last { get; private set; }

        public PlateStamp(WorkshopConfig config, ulong seed)
        {
            if (config.plates < 1 || config.plates > HighestNumber - LowestNumber) throw new ArgumentException("The workshop cannot number that many plates.");
            var rng = new Rng(seed);
            numbers = new int[config.plates];
            stamped = new bool[config.plates];
            for (int i = 0; i < numbers.Length; i++)
            {
                int number;
                do number = rng.Range(LowestNumber, HighestNumber);
                while (Array.IndexOf(numbers, number) >= 0);
                numbers[i] = number;
            }
        }

        public int Number(int plate) => numbers[plate];

        public bool Stamped(int plate) => stamped[plate];

        // The plate whose turn it is, or -1 once all are stamped.
        public int Next
        {
            get
            {
                int next = -1;
                for (int i = 0; i < numbers.Length; i++)
                    if (!stamped[i] && (next < 0 || numbers[i] < numbers[next])) next = i;
                return next;
            }
        }

        // False for any plate but the lowest one left.
        public bool Stamp(int plate)
        {
            if (plate < 0 || plate != Next) return false;
            stamped[plate] = true;
            Last = numbers[plate];
            Count++;
            return true;
        }
    }
}
