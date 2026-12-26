using System;

namespace Hidden.Game
{
    // Where every piece of the laundry goes, y down from the top left; the belt hangs from the top and the baskets stand on the bottom, near the thumb.
    public sealed class LaundryLayout : JobLayout
    {
        public const int Baskets = 3;
        // Pieces in sight on the belt; the rest wait beyond its left end.
        public const int Places = 3;
        public const int Rollers = 8;
        // Pixels per art unit.
        public const float WasherUnit = 7f;
        public const float BeltPieceUnit = 4.2f;
        public const float HeldPieceUnit = 7f;
        public const float BasketPieceUnit = 3f;
        public const float BasketUnit = 2f;
        public const float PlacePitch = 275f;
        // Degrees a held piece is turned.
        public const float HeldTurnDegrees = 10f;
        public const int BasketPieces = 2;

        // The frame's line is centred on the concept's 320x330 box, so it reaches half a line further out on every side.
        const float FrameWidth = 320f + FrameStroke;
        const float FrameHeight = 330f + FrameStroke;
        const float FrameY = 1720f - FrameStroke / 2f;

        // The two shirts in a basket stand a little left and a little right of its middle, in the concept's pixels from the rim.
        static readonly float[] BasketPieceX = { -40f, 44f };
        static readonly float[] BasketPieceY = { -10f, -16f };
        static readonly float[] BasketPieceTurns = { 14f, -12f };

        const float FirstColumn = 190f;
        const float ColumnPitch = 350f;
        const float ColumnWidth = 330f;
        const float NearestPlace = 700f;
        const float PieceY = 930f;
        const float PieceTap = 260f;
        const float BeltY = 1000f;
        const float RollerSize = 60f;
        const float RollerPitch = 135f;
        const float RollerX = 70f;

        public LaundryLayout(float width, float height) : base(width, height)
        {
        }

        public Box Sorted => Count;
        public Box Washer(int i) => Around(Column(i), 700f, 0f, 0f);
        public Box Belt => Band(BeltY, 120f);
        public Box BeltTop => Band(BeltY, 24f);
        public Box Roller(int i) => Around(RollerX + RollerPitch * i, 1072f, RollerSize, RollerSize);
        // The middle of a piece on the belt; a place one past the last is where the next one slides in from.
        public Box Piece(int place) => Around(NearestPlace - PlacePitch * place, PieceY, PieceTap, PieceTap);

        // The lower part is measured from the real bottom edge.
        public Box Basket(int i) => Low(Column(i) - ColumnWidth / 2f, 1720f, ColumnWidth, 330f);
        // The middle of a basket's rim, where its drawing has its pivot.
        public Box BasketMiddle(int i) => Low(Column(i), 1800f, 0f, 0f);
        // The dashed frame around the basket a held piece would drop into.
        public Box BasketFrame(int i) => Low(Column(i) - FrameWidth / 2f, FrameY, FrameWidth, FrameHeight);
        // The middle of one of the shirts in a basket; the second sits a little higher than the first.
        public Box BasketPiece(int i, int n) => Low(Column(i) + BasketPieceX[n], 1800f + BasketPieceY[n], 0f, 0f);
        // Counter-clockwise, as Unity turns things.
        public static float BasketPieceTurn(int n) => BasketPieceTurns[n];
        public Box BasketLabel(int i) => Low(Column(i) - ColumnWidth / 2f, 2064f, ColumnWidth, 64f);

        // Letting go anywhere below the belt means the nearest basket; on or above the belt it means none.
        public int BasketAt(float x, float y)
        {
            if (y <= Ledge.Bottom) return -1;
            int i = (int)Math.Floor(Across(x) * Baskets);
            return Math.Max(0, Math.Min(Baskets - 1, i));
        }

        static float Column(int i) => FirstColumn + ColumnPitch * i;
    }
}
