using System;

namespace Hidden.Game
{
    // Where every piece of the laundry goes, y down from the top left; the belt hangs from the top and the baskets stand on the bottom, near the thumb.
    public sealed class LaundryLayout
    {
        public const int Baskets = 3;
        // Pieces in sight on the belt; the rest wait beyond its left end.
        public const int Places = 3;
        public const int Rollers = 8;
        public const float TitleFont = 68f;
        public const float PayFont = 60f;
        public const float CountFont = 46f;
        public const float LabelFont = 42f;
        public const float HintFont = 44f;
        public const float ButtonFont = 60f;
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
        public const float FrameStroke = 8f;
        public const float FrameRadius = 20f;
        public const float FrameDash = 22f;
        public const float FrameGap = 16f;

        const float FrameWidth = 320f + FrameStroke;
        const float FrameHeight = 330f + FrameStroke;
        const float FrameY = 1720f - FrameStroke / 2f;

        // The two shirts in a basket stand a little left and a little right of its middle, in the concept's pixels from the rim.
        static readonly float[] BasketPieceX = { -40f, 44f };
        static readonly float[] BasketPieceY = { -10f, -16f };
        static readonly float[] BasketPieceTurns = { 14f, -12f };

        const float MinTap = 120f;
        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 480f;
        const float PayWidth = 380f;
        const float CountX = 60f;
        const float CountY = 230f;
        const float CountHeight = 70f;
        const float WallBottom = 1192f;
        const float LedgeBottom = 1232f;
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

        readonly float width;
        readonly float height;
        readonly float columnX;
        readonly float tap;

        public float Unit { get; }

        public LaundryLayout(float width, float height)
        {
            this.width = width;
            this.height = height;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            tap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box BackIcon => At(HeaderInset, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(columnX, 0f, Math.Max(BackTapWidth * Unit, tap), HeaderHeight * Unit);
        public Box Title => At(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Pay => At(ConceptWidth - HeaderInset - PayWidth, 0f, PayWidth, HeaderHeight);
        public Box Wall => new Box(0f, HeaderHeight * Unit, width, (WallBottom - HeaderHeight) * Unit);
        public Box Ledge => new Box(0f, WallBottom * Unit, width, (LedgeBottom - WallBottom) * Unit);
        public Box Sorted => At(CountX, CountY, 640f, CountHeight);
        public Box Seconds => At(ConceptWidth - CountX - 300f, CountY, 300f, CountHeight);
        public Box Bar => At(CountX, 330f, ConceptWidth - 2f * CountX, 34f);
        public Box Washer(int i) => Around(Column(i), 700f, 0f, 0f);
        public Box Belt => new Box(0f, BeltY * Unit, width, 120f * Unit);
        public Box BeltTop => new Box(0f, BeltY * Unit, width, 24f * Unit);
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
        public Box Hint => Low(60f, 2160f, 960f, 170f);
        // Takes the hint's place once everything is sorted.
        public Box Finish => Low(60f, 2184f, 960f, 146f);

        // Letting go anywhere below the belt means the nearest basket; on or above the belt it means none.
        public int BasketAt(float x, float y)
        {
            if (y <= Ledge.Bottom) return -1;
            int i = (int)Math.Floor((x - columnX) / Unit / ConceptWidth * Baskets);
            return Math.Max(0, Math.Min(Baskets - 1, i));
        }

        static float Column(int i) => FirstColumn + ColumnPitch * i;

        Box Around(float x, float y, float w, float h) => At(x - w / 2f, y - h / 2f, w, h);

        Box Low(float x, float y, float w, float h) => new Box(columnX + x * Unit, height - (ConceptHeight - y) * Unit, w * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
