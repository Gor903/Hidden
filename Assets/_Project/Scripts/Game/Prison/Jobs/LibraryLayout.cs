using System;

namespace Hidden.Game
{
    // The library: one shelf on the wall and one by the thumb, each with its own books.
    public sealed class LibraryLayout : JobLayout
    {
        public const int Shelves = 2;
        public const int MostBooks = 6;
        // Below this a number is too narrow to read and a book too thin to take.
        public const float NumberFont = 88f;
        // Pixels per art unit.
        public const float BookUnit = 5f;
        public const float TickUnit = 4f;

        const float CaseX = 60f;
        const float CaseWidth = 960f;
        const float CaseHeight = 760f;
        const float WallCaseY = 400f;
        const float LowCaseY = 1290f;
        const float Board = 24f;
        const float BookGap = 6f;
        const float BookHeight = 640f;

        readonly int perShelf;

        public LibraryLayout(float width, float height, int perShelf) : base(width, height)
        {
            this.perShelf = perShelf;
        }

        public Box Case(int shelf) => Part(shelf, 0f, 0f, CaseWidth, CaseHeight);
        // The dark inside, over the board the books stand on.
        public Box Inside(int shelf) => Part(shelf, Board, Board, CaseWidth - 2f * Board, CaseHeight - 2f * Board);

        // Places run along the first shelf, then along the next.
        public Box Place(int place)
        {
            float pitch = (CaseWidth - 2f * Board) / perShelf;
            return Part(place / perShelf, Board + place % perShelf * pitch + BookGap, CaseHeight - Board - BookHeight, pitch - 2f * BookGap, BookHeight);
        }

        // Where a book's foot stands.
        public Box Foot(int place)
        {
            Box box = Place(place);
            return new Box(box.X + box.W / 2f, box.Bottom, 0f, 0f);
        }

        public Box Frame(int place) => Framed(Place(place));

        // The place under a point of either shelf, or -1 beside them.
        public int PlaceAt(float x, float y)
        {
            for (int shelf = 0; shelf < Shelves; shelf++)
            {
                Box box = Case(shelf);
                if (x < box.X || x > box.Right || y < box.Y || y > box.Bottom) continue;
                int column = (int)Math.Floor((x - Inside(shelf).X) / Inside(shelf).W * perShelf);
                return shelf * perShelf + Math.Max(0, Math.Min(perShelf - 1, column));
            }
            return -1;
        }

        Box Part(int shelf, float x, float y, float w, float h) => shelf == 0 ? At(CaseX + x, WallCaseY + y, w, h) : Low(CaseX + x, LowCaseY + y, w, h);
    }
}
