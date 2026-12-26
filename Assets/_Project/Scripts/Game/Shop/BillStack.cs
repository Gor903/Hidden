using System;
using System.Collections.Generic;

namespace Hidden.Game
{
    // The pictures of the money packs, taken from the concept: a 120x54 box, x from -60 and y from -30 down.
    public static class BillStack
    {
        public enum PieceKind { Bill, Dark, Light, Band }

        public readonly struct Piece
        {
            public readonly PieceKind Kind;
            public readonly Box Box;
            // Clockwise, about the middle of the box.
            public readonly float Degrees;

            public Piece(PieceKind kind, Box box, float degrees = 0f)
            {
                Kind = kind;
                Box = box;
                Degrees = degrees;
            }
        }

        public const float Width = 120f;
        public const float Height = 54f;
        public const float Left = -60f;
        public const float Top = -30f;

        public const float BillWidth = 38f;
        const float BillHeight = 24f;
        const float SlabHeight = 8f;
        const float SlabStep = 5f;
        const float SlabDrop = 8f;
        const float BillRise = 3f;
        const float BandHalf = 5f;
        const float BandAbove = 9f;
        const float BandExtra = 24f;

        // A pack beyond the last draws the last, and one before the first the first.
        public static IReadOnlyList<Piece> Of(int pack)
        {
            var pieces = new List<Piece>();
            switch (Math.Max(0, Math.Min(pack, 3)))
            {
                case 0:
                    Bill(pieces, -9f, 3f, -12f);
                    Bill(pieces, 9f, 0f, 8f);
                    break;
                case 1:
                    Stack(pieces, 0f, 4f, 3);
                    break;
                case 2:
                    Stack(pieces, -22f, 4f, 3);
                    Stack(pieces, 22f, 4f, 4);
                    break;
                default:
                    Stack(pieces, -38f, 4f, 3);
                    Stack(pieces, 38f, 4f, 3);
                    Stack(pieces, 0f, 8f, 5);
                    break;
            }
            return pieces;
        }

        static void Bill(List<Piece> pieces, float x, float y, float degrees) =>
            pieces.Add(new Piece(PieceKind.Bill, new Box(x - BillWidth / 2f, y - BillHeight / 2f, BillWidth, BillHeight), degrees));

        static void Stack(List<Piece> pieces, float x, float y, int slabs)
        {
            for (int i = 0; i < slabs; i++)
                pieces.Add(new Piece(i % 2 == 0 ? PieceKind.Dark : PieceKind.Light, new Box(x - BillWidth / 2f, y - SlabStep * i + SlabDrop, BillWidth, SlabHeight)));
            Bill(pieces, x, y - SlabStep * slabs + BillRise, 0f);
            pieces.Add(new Piece(PieceKind.Band, new Box(x - BandHalf, y - SlabStep * slabs - BandAbove, 2f * BandHalf, SlabStep * slabs + BandExtra)));
        }
    }
}
