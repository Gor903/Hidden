using System;

namespace Hidden.Game
{
    // Where every piece of the end screen goes, y down from the top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class EscapedLayout
    {
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float HeadingFont = 50f;
        public const float RowFont = 42f;
        public const float AmountFont = 50f;
        public const float TotalFont = 56f;
        public const float NothingFont = 42f;
        public const float KitShopFont = 54f;
        public const float PlayFont = 60f;
        // Canvas pixels of the concept per art unit.
        public const float FigureArtUnit = 7.4f;
        public const float IconPixels = 90f;
        public const float IconArtUnits = 48f;
        // The heart fills its picture, the drawn icons leave a border.
        public const float HeartPixels = 66f;
        public const float TotalBillHeight = 54f;

        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float TitleX = 48f;
        const float TitleWidth = 560f;
        const float BalanceRight = 1032f;
        const float BalanceWidth = 380f;
        const float StageHeight = 760f;
        const float GrassY = 800f;
        const float GrassHeight = 152f;
        const float FeetX = 560f;
        const float FeetY = 880f;
        const float SpotWidth = 398f;
        const float SpotHeight = 96f;
        const float CoreWidth = 208f;
        const float CoreHeight = 48f;
        const float Side = 48f;
        const float HeadingY = 1000f;
        const float HeadingHeight = 57f;
        const float RowsY = 1074f;
        const float RowHeight = 122f;
        const float RowPitch = 138f;
        const float IconCentreX = 74f;
        const float TextX = 146f;
        const float TextWidth = 600f;
        const float AmountInset = 30f;
        const float AmountWidth = 200f;
        // Wider than a row's: the sum is set larger, and a phone's font can be wider than the editor's.
        const float TotalAmountWidth = 330f;
        const float TotalTextX = 30f;
        const float ButtonHeight = 150f;
        const float ButtonWidth = 480f;
        const float ButtonRightX = 552f;
        const float ButtonsTopAboveBottom = 390f;
        const float PlayHeight = 146f;
        const float PlayAboveBottom = 70f;

        readonly float columnX;
        readonly float width;
        readonly float height;

        public float Unit { get; }

        public EscapedLayout(float width, float height)
        {
            this.width = width;
            this.height = height;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box Title => At(TitleX, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(BalanceRight - BalanceWidth, 0f, BalanceWidth, HeaderHeight);

        public Box Stage => new Box(0f, HeaderHeight * Unit, width, StageHeight * Unit);
        public Box Grass => new Box(0f, GrassY * Unit, width, GrassHeight * Unit);
        public Box Moon => At(800f, 280f, 120f, 120f);
        public Box Gate => At(90f, 420f, 220f, 380f);
        public Box Opening => At(130f, 470f, 140f, 330f);
        // The middle of his feet.
        public Box FigureFeet => At(FeetX, FeetY, 0f, 0f);
        public float FigureUnit => FigureArtUnit * Unit;
        // The floor marks under his feet: the lit ring and the dark middle.
        public Box Spot => At(FeetX - SpotWidth / 2f, FeetY - SpotHeight / 2f, SpotWidth, SpotHeight);
        public Box SpotCore => At(FeetX - CoreWidth / 2f, FeetY - CoreHeight / 2f, CoreWidth, CoreHeight);

        public Box Heading => At(Side, HeadingY, ConceptWidth - 2f * Side, HeadingHeight);
        public Box Row(int i) => At(Side, RowsY + RowPitch * i, ConceptWidth - 2f * Side, RowHeight);
        // The pieces of a row are measured from the row's own corner.
        public Box RowIcon => Icon(IconPixels);
        public Box RowHeart => Icon(HeartPixels);
        public Box RowText => new Box(TextX * Unit, 0f, TextWidth * Unit, RowHeight * Unit);
        public Box RowAmount => Amount(AmountWidth);

        // The sum stands where the next row would.
        public Box Total(int rows) => Row(rows);
        public Box TotalLabel => new Box(TotalTextX * Unit, 0f, (TextWidth - TotalTextX) * Unit, RowHeight * Unit);
        public Box TotalAmount => Amount(TotalAmountWidth);
        public Box Nothing => At(Side, RowsY, ConceptWidth - 2f * Side, RowHeight);

        // The buttons are measured from the real bottom edge, so a tall screen keeps them under the thumb.
        public Box KitButton => Bottom(Side, ButtonWidth, ButtonsTopAboveBottom, ButtonHeight);
        public Box ShopButton => Bottom(ButtonRightX, ButtonWidth, ButtonsTopAboveBottom, ButtonHeight);
        public Box PlayAgain => Bottom(Side, ConceptWidth - 2f * Side, PlayAboveBottom + PlayHeight, PlayHeight);

        Box Amount(float w) => new Box((ConceptWidth - 2f * Side - AmountInset - w) * Unit, 0f, w * Unit, RowHeight * Unit);

        Box Icon(float size) => new Box((IconCentreX - size / 2f) * Unit, (RowHeight - size) / 2f * Unit, size * Unit, size * Unit);

        Box Bottom(float x, float w, float topAboveBottom, float h) => new Box(columnX + x * Unit, height - topAboveBottom * Unit, w * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
