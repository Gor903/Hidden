using System;
using Hidden.Core;

namespace Hidden.Game
{
    // Where every piece of the daily gift's screen goes, y down from the top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class GiftLayout
    {
        public const int Cards = GiftRecord.Round;
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float HeadlineFont = 58f;
        public const float SubFont = 40f;
        public const float CardFont = 34f;
        public const float TakeFont = 56f;
        public const float ConnectFont = 40f;
        public const float NoteFont = 38f;
        public const float CardBorder = 5f;
        public const float TakeBillHeight = 56f;
        public const float TakeGap = 22f;
        // Pixels per art unit of the drawings on the stage, and how far the arms swing out and the envelope is turned.
        public const float WindowUnit = 8f;
        public const float FigureUnit = 7.6f;
        public const float EnvelopeUnit = 5f;
        public const float EnvelopeTurn = 6f;
        public const float NearTurn = -14f;
        public const float FarTurn = 58f;
        public const float FarTurnEmpty = 14f;

        const float MinTap = 120f;
        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 440f;
        const float BalanceWidth = 400f;
        const float Inner = ConceptWidth - 2f * HeaderInset;
        const float CardGap = 14f;
        const float CardWidth = (Inner - (Cards - 1) * CardGap) / Cards;
        const float CardHeight = 190f;

        readonly float width;
        readonly float columnX;
        readonly float tap;

        public float Unit { get; }

        public GiftLayout(float width, float height)
        {
            this.width = width;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            tap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => Across(0f, HeaderHeight);
        public Box BackIcon => At(HeaderInset, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(columnX, 0f, Math.Max(BackTapWidth * Unit, tap), HeaderHeight * Unit);
        public Box Title => At(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);

        public Box Wall => Across(HeaderHeight, 718f);
        public Box Skirting => Across(910f, 30f);
        public Box Floor => Across(940f, 180f);
        public Box Sheet => At(640f, 760f, 400f, 60f);
        public Box Blanket => At(640f, 800f, 400f, 120f);
        public Box BedLeg(int i) => At(i == 0 ? 640f : 1010f, 900f, 30f, 60f);
        public Box Spot => At(265.75f, 880.6f, 408.5f, 98.8f);
        public Box FootShadow => At(363.6f, 901.3f, 212.8f, 49.4f);
        // The points where a drawing's own pivot goes; the boxes have no size.
        public Box Window => At(170f, 385f, 0f, 0f);
        public Box Feet => At(470f, 941.2f, 0f, 0f);
        public Box Envelope => At(730f, 640f, 0f, 0f);

        public Box Headline => At(HeaderInset, 1166f, Inner, 76f);
        public Box Sub => At(HeaderInset, 1244f, Inner, 56f);
        public Box Card(int i) => At(HeaderInset + i * (CardWidth + CardGap), 1322f, CardWidth, CardHeight);

        // The pieces of a card are measured from the card's own corner.
        public Box CardInside => InCard(CardBorder, CardBorder, CardWidth - 2f * CardBorder, CardHeight - 2f * CardBorder);
        public Box CardName => InCard(8f, 44f, CardWidth - 16f, 46f);
        public Box CardWorth => InCard(8f, 97f, CardWidth - 16f, 46f);

        public Box Take => At(HeaderInset, 1630f, Inner, 146f);
        public Box Connect => At(HeaderInset, 1840f, Inner, 98f);
        public Box ConnectDot => new Box(30f * Unit, 34f * Unit, 30f * Unit, 30f * Unit);
        public Box ConnectText => new Box(86f * Unit, 0f, (Inner - 116f) * Unit, 98f * Unit);
        public Box Note => At(HeaderInset, 1964f, Inner, 120f);

        Box InCard(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        // The stage's flat colours reach both edges on a screen wider than the concept.
        Box Across(float y, float h) => new Box(0f, y * Unit, width, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
