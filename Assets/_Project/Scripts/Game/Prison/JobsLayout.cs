using System;

namespace Hidden.Game
{
    // Where every piece of the jobs list goes, y down from the top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class JobsLayout
    {
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float SubFont = 36f;
        public const float NameFont = 46f;
        public const float InfoFont = 36f;
        public const float PayFont = 50f;
        public const float WorkFont = 42f;
        // Room kept clear at each side of the words in the work button.
        public const float WorkMargin = 14f;
        public const float IconPixels = 170f;
        public const float IconArtUnits = 48f;
        public const float BillHeight = 44f;
        public const float BillGap = 12f;

        const float MinTap = 120f;
        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 400f;
        const float BalanceWidth = 440f;
        const float Side = 40f;
        const float SubY = 222f;
        const float SubHeight = 60f;
        const float GridY = 304f;
        const float Gap = 22f;
        const int Columns = 2;
        const float CardWidth = 489f;
        const float CardHeight = 466f;
        const float Inset = 24f;
        const float RowY = 354f;
        const float RowHeight = 90f;
        const float WorkWidth = 224f;

        readonly float width;
        readonly float columnX;
        readonly float tap;

        public float Unit { get; }

        public JobsLayout(float width, float height)
        {
            this.width = width;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            tap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box BackIcon => At(HeaderInset, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(columnX, 0f, Math.Max(BackTapWidth * Unit, tap), HeaderHeight * Unit);
        public Box Title => At(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);
        public Box Sub => At(Side, SubY, ConceptWidth - 2f * Side, SubHeight);

        public Box Card(int i) => At(Side + i % Columns * (CardWidth + Gap), GridY + i / Columns * (CardHeight + Gap), CardWidth, CardHeight);

        // The pieces of a card are measured from the card's own corner.
        public Box Icon => InCard((CardWidth - IconPixels) / 2f, 22f, IconPixels, IconPixels);
        public Box Name => InCard(Inset, 200f, CardWidth - 2f * Inset, 62f);
        public Box Info => InCard(Inset, 268f, CardWidth - 2f * Inset, 56f);
        public Box Pay => InCard(Inset, RowY, CardWidth - 3f * Inset - WorkWidth, RowHeight);
        public Box Work => InCard(CardWidth - Inset - WorkWidth, RowY, WorkWidth, RowHeight);

        // Measured from the work button's own corner.
        public Box WorkLabel => new Box(WorkMargin * Unit, 0f, Work.W - 2f * WorkMargin * Unit, Work.H);

        Box InCard(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
