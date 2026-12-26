using System;

namespace Hidden.Core
{
    // The laundry job: every piece on the belt goes to the basket of its kind; nothing here can be lost, only finished.
    public sealed class LaundrySort : JobTask
    {
        public const int Kinds = 3;

        readonly ClothesKind[] pieces;
        // What is still to be sorted, nearest first, as places in `pieces`.
        readonly int[] waiting;

        public override int Total => pieces.Length;
        public int Left => Total - Count;
        public int Sorted => Count;

        public LaundrySort(int each, ulong seed)
        {
            if (each < 1) throw new ArgumentException("The laundry needs at least one piece of each kind.");
            pieces = new ClothesKind[each * Kinds];
            waiting = new int[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = (ClothesKind)(i % Kinds);
                waiting[i] = i;
            }
            new Rng(seed).Shuffle(pieces);
        }

        public ClothesKind KindOf(int piece) => pieces[piece];

        // The piece at a place on the belt, counted from the nearest, or -1 past the end.
        public int At(int place) => place >= 0 && place < Left ? waiting[place] : -1;

        // False for the wrong basket: the piece stays where it was on the belt.
        public bool Drop(int place, ClothesKind basket)
        {
            int piece = At(place);
            if (piece < 0 || pieces[piece] != basket) return false;
            Count++;
            for (int i = place; i < Left; i++) waiting[i] = waiting[i + 1];
            return true;
        }
    }
}
