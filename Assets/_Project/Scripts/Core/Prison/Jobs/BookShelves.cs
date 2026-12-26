using System;

namespace Hidden.Core
{
    // The library: on every shelf the numbers must grow from left to right; a book put in its own place changes places with the one there.
    public sealed class BookShelves : JobTask
    {
        const int LowestNumber = 10;
        const int HighestNumber = 99;

        readonly int[] numbers;

        public int Shelves { get; }
        public int PerShelf { get; }
        public override int Total => numbers.Length;

        public BookShelves(LibraryConfig config, ulong seed)
        {
            if (config.shelves < 1 || config.booksPerShelf < 2 || config.booksPerShelf > HighestNumber - LowestNumber) throw new ArgumentException("A shelf needs at least two books, each with a number of its own.");
            Shelves = config.shelves;
            PerShelf = config.booksPerShelf;
            var rng = new Rng(seed);
            numbers = new int[Shelves * PerShelf];
            var shelf = new int[PerShelf];
            for (int s = 0; s < Shelves; s++)
            {
                for (int i = 0; i < shelf.Length; i++) shelf[i] = 0;
                for (int i = 0; i < shelf.Length; i++)
                {
                    int number;
                    do number = rng.Range(LowestNumber, HighestNumber);
                    while (Array.IndexOf(shelf, number) >= 0);
                    shelf[i] = number;
                }
                Array.Sort(shelf);
                // Mixed so that no book starts in its place and every shelf needs the same number of moves.
                for (int i = shelf.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i);
                    int kept = shelf[i];
                    shelf[i] = shelf[j];
                    shelf[j] = kept;
                }
                Array.Copy(shelf, 0, numbers, s * PerShelf, PerShelf);
            }
        }

        // Places run along the first shelf, then along the next.
        public int Number(int place) => numbers[place];

        public bool InPlace(int place) => PlaceOf(place) == place;

        // Where the book at that place belongs, on the same shelf.
        public int PlaceOf(int place)
        {
            int first = place / PerShelf * PerShelf;
            int lower = 0;
            for (int i = first; i < first + PerShelf; i++)
                if (numbers[i] < numbers[place]) lower++;
            return first + lower;
        }

        // False unless the book belongs there: it goes back, so a book that stands right is never moved away.
        public bool Put(int from, int to)
        {
            if (from < 0 || from >= numbers.Length || from == to || PlaceOf(from) != to) return false;
            int moved = numbers[from];
            numbers[from] = numbers[to];
            numbers[to] = moved;
            Count += InPlace(from) ? 2 : 1;
            return true;
        }
    }
}
