using System;

namespace Hidden.Game
{
    // What the three screens with a prisoner share: the header, his cell and what he says; y down from the top left, in the concept's 1080x2400 pixels.
    public abstract class TalkLayout
    {
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float NameFont = 36f;
        public const float SpeechFont = 48f;
        public const float ButtonFont = 56f;
        // Pixels per art unit of the drawings.
        public const float WindowUnit = 8f;
        public const float PointerUnit = 4f;

        protected const float Side = 48f;
        protected const float Inner = ConceptWidth - 2f * Side;
        protected const float ButtonHeight = 146f;

        const float MinTap = 120f;
        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 500f;
        const float BalanceWidth = 370f;
        const float SkirtingHeight = 30f;
        const float FeetX = 540f;
        // The glow and the shadow under him, per pixel of his art unit.
        const float SpotHalfWidth = 26.875f;
        const float SpotHalfHeight = 6.5f;
        const float ShadowHalfWidth = 14f;
        const float ShadowHalfHeight = 3.25f;
        const float SpotAboveFeet = 12f;
        const float SpeechInset = 44f;
        const float NameY = 30f;
        const float NameHeight = 48f;
        const float WordsY = 84f;
        const float WordsAboveBottom = 28f;
        const float PointerX = 494f;

        readonly float width;
        readonly float height;
        readonly float columnX;
        readonly float tap;
        readonly float floorY;
        readonly float floorHeight;
        readonly float feetY;
        readonly float speechY;
        readonly float speechHeight;

        public float Unit { get; }
        // Pixels per art unit of the prisoner, already in this screen's own size.
        public float FigureUnit { get; }

        protected TalkLayout(float width, float height, float floorY, float floorHeight, float feetY, float figureUnit, float speechY, float speechHeight)
        {
            this.width = width;
            this.height = height;
            this.floorY = floorY;
            this.floorHeight = floorHeight;
            this.feetY = feetY;
            this.speechY = speechY;
            this.speechHeight = speechHeight;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            FigureUnit = figureUnit * Unit;
            tap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => Across(0f, HeaderHeight);
        public Box BackIcon => At(Side, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(columnX, 0f, Math.Max(BackTapWidth * Unit, tap), HeaderHeight * Unit);
        public Box Title => At(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - Side - BalanceWidth, 0f, BalanceWidth, HeaderHeight);

        public Box Wall => Across(HeaderHeight, floorY - SkirtingHeight - HeaderHeight);
        public Box Skirting => Across(floorY - SkirtingHeight, SkirtingHeight);
        public Box Floor => Across(floorY, floorHeight);
        // The points where a drawing's own pivot goes have no size.
        public Box Feet => At(FeetX, feetY, 0f, 0f);
        public Box Spot => Under(SpotHalfWidth, SpotHalfHeight);
        public Box FootShadow => Under(ShadowHalfWidth, ShadowHalfHeight);

        public Box Speech => At(Side, speechY, Inner, speechHeight);
        // The pieces of the speech are measured from its own corner.
        public Box SpeechPointer => Inside(PointerX, 0f, 0f, 0f);
        public Box SpeechName => Inside(SpeechInset, NameY, Inner - 2f * SpeechInset, NameHeight);
        public Box SpeechWords => Inside(SpeechInset, WordsY, Inner - 2f * SpeechInset, speechHeight - WordsY - WordsAboveBottom);

        Box Under(float halfWidth, float halfHeight)
        {
            float artUnit = FigureUnit / Unit;
            return At(FeetX - halfWidth * artUnit, feetY - SpotAboveFeet - halfHeight * artUnit, 2f * halfWidth * artUnit, 2f * halfHeight * artUnit);
        }

        // The stage's flat colours reach both edges on a screen wider than the concept.
        Box Across(float y, float h) => new Box(0f, y * Unit, width, h * Unit);

        protected Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);

        protected Box Inside(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        // Measured from the real bottom edge, so a tall screen keeps the buttons under the thumb.
        protected Box Button(float above) => new Box(columnX + Side * Unit, height - (above + ButtonHeight) * Unit, Inner * Unit, ButtonHeight * Unit);
    }
}
