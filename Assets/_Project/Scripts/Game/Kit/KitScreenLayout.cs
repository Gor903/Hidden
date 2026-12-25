using System;

namespace Hidden.Game
{
    // Where every piece of the escape kit screen goes, y down from the top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class KitScreenLayout
    {
        const float MinTap = 120f;

        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float HeadingFont = 50f;
        public const float SubFont = 36f;
        public const float CardNameFont = 38f;
        public const float CardPriceFont = 44f;
        public const float TagFont = 32f;
        public const float NameFont = 58f;
        public const float InfoFont = 42f;
        public const float ChipFont = 34f;
        public const float ButtonFont = 60f;
        public const float ChoiceFont = 46f;
        public const float CardBorder = 6f;
        public const float ChipPadding = 24f;
        public const float ChipGap = 18f;
        public const float TagPadding = 16f;

        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 400f;
        const float BalanceWidth = 440f;
        const float Side = 40f;
        const float HeadingY = 240f;
        const float HeadingHeight = 57f;
        const float SubY = 303f;
        const float SubHeight = 42f;
        const float GridY = 372f;
        const float Gap = 24f;
        const float CardHeight = 520f;
        const int Columns = 3;
        const float PictureY = 70f;
        const float PictureSize = 240f;
        const float CardNameY = 328f;
        const float CardNameHeight = 44f;
        const float CardPriceY = 384f;
        const float CardPriceHeight = 50f;
        const float CardTakenY = 446f;
        const float CardTakenHeight = 44f;
        const float TagHeight = 49f;
        const float InfoHeight = 700f;
        const float InfoBottom = 48f;
        const float NameHeight = 67f;
        const float InfoTextY = 83f;
        const float InfoTextHeight = 114f;
        const float ChipsY = 222f;
        const float ChipHeight = 67f;
        const float ChoiceY = 400f;
        const float ChoiceHeight = 120f;
        const float ButtonY = 544f;
        const float ButtonHeight = 156f;

        readonly float columnX;
        readonly float width;
        readonly float infoY;
        readonly float tap;

        public float Unit { get; }

        public KitScreenLayout(float width, float height)
        {
            this.width = width;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            tap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;
            // A tall screen keeps the buttons at the bottom, under the thumb, and the spare height goes above them.
            infoY = height - (InfoBottom + InfoHeight) * Unit;
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box BackIcon => At(HeaderInset, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(columnX, 0f, Math.Max(BackTapWidth * Unit, tap), HeaderHeight * Unit);
        public Box Title => At(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);
        public Box Heading => At(Side, HeadingY, ConceptWidth - 2f * Side, HeadingHeight);
        public Box Sub => At(Side, SubY, ConceptWidth - 2f * Side, SubHeight);

        public Box Card(int i)
        {
            float w = (ConceptWidth - 2f * Side - (Columns - 1) * Gap) / Columns;
            return At(Side + i % Columns * (w + Gap), GridY + i / Columns * (CardHeight + Gap), w, CardHeight);
        }

        // The pieces of a card are measured from the card's own corner.
        public Box CardPicture => new Box((Card(0).W - PictureSize * Unit) / 2f, PictureY * Unit, PictureSize * Unit, PictureSize * Unit);
        public Box CardName => InCard(CardNameY, CardNameHeight);
        public Box CardPrice => InCard(CardPriceY, CardPriceHeight);
        public Box CardTaken => InCard(CardTakenY, CardTakenHeight);

        // Right aligned inside the border; the width is the text's.
        public Box CardTag(float textWidth)
        {
            float w = textWidth + 2f * TagPadding * Unit;
            return new Box(Card(0).W - CardBorder * Unit - w, CardBorder * Unit, w, TagHeight * Unit);
        }

        public Box Name => Info(0f, NameHeight);
        public Box InfoText => Info(InfoTextY, InfoTextHeight);
        public Box Chip(float x, float textWidth) => new Box(Name.X + x, infoY + ChipsY * Unit, textWidth + 2f * ChipPadding * Unit, ChipHeight * Unit);
        public Box Choice => Info(ChoiceY, ChoiceHeight);
        public Box Button => Info(ButtonY, ButtonHeight);

        Box Info(float y, float h) => new Box(columnX + Side * Unit, infoY + y * Unit, (ConceptWidth - 2f * Side) * Unit, h * Unit);

        Box InCard(float y, float h) => new Box(CardBorder * Unit, y * Unit, Card(0).W - 2f * CardBorder * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
