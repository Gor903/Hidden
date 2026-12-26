using System;

namespace Hidden.Core
{
    // The mail room: letters come one by one and each goes to the hole with its cell's number.
    public sealed class MailSort : JobTask
    {
        // One for every cell of the prison.
        public const int Holes = PrisonMap.Rooms;

        // The hole of each letter, from 0; its number is one more.
        readonly int[] letters;
        readonly int[] posted = new int[Holes];

        public override int Total => letters.Length;

        public MailSort(MailConfig config, ulong seed)
        {
            if (config.letters < 1) throw new ArgumentException("The mail room needs at least one letter.");
            var rng = new Rng(seed);
            var round = new int[Holes];
            for (int i = 0; i < round.Length; i++) round[i] = i;
            letters = new int[config.letters];
            for (int i = 0; i < letters.Length; i++)
            {
                // Every cell gets a letter before any gets a second one.
                if (i % Holes == 0) rng.Shuffle(round);
                letters[i] = round[i % Holes];
            }
        }

        // The hole of a letter in the pile, counted from the top one, or -1 past the end.
        public int At(int place) => place >= 0 && Count + place < letters.Length ? letters[Count + place] : -1;

        // How many letters lie in a hole.
        public int Posted(int hole) => posted[hole];

        // False for the wrong hole: the letter stays on top.
        public bool Drop(int hole)
        {
            if (hole < 0 || At(0) != hole) return false;
            posted[hole]++;
            Count++;
            return true;
        }
    }
}
