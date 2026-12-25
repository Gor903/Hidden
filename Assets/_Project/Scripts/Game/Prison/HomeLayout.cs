using System;

namespace Hidden.Game
{
    // Where the home screen's parts go inside the safe area, y down from its top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class HomeLayout
    {
        public const int Buttons = 4;
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float HintFont = 40f;
        public const float EscapeFont = 54f;
        public const float LevelFont = 34f;
        public const float ButtonFont = 42f;
        public const float TagFont = 34f;
        public const float IconPixels = 110f;
        public const float IconArtUnits = 48f;
        public const float PopupTitleFont = 64f;
        public const float PopupTextFont = 42f;
        public const float PopupOkFont = 60f;
        // The popup's picture is drawn at this many pixels per art unit, with its middle here.
        public const float PopupArtUnit = 3.5f;
        // Where the figures' feet are in the popup's art, and how far each arm swings out to its side (positive is toward the screen's right).
        public const float PopupFeetY = 31f;
        public const float PopupGuardNearTurn = -10f;
        public const float PopupGuardFarTurn = 62f;
        public const float PopupPlayerNearTurn = -20f;
        public const float PopupPlayerFarTurn = 20f;

        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float TitleWidth = 560f;
        const float BalanceWidth = 380f;
        const float Side = 40f;
        const float FooterHeight = 498f;
        const float HintAboveBottom = 480f;
        const float HintHeight = 90f;
        const float ButtonBottom = 48f;
        const float ButtonHeight = 240f;
        const float ButtonGap = 18f;
        const float EscapeShare = 1.25f;
        const float TagHeight = 46f;
        const float TagPadding = 17f;
        const float YouAboveFeet = 228f;
        const float PopupX = 70f;
        const float PopupY = 640f;
        const float PopupWidth = 940f;
        const float PopupHeight = 900f;
        const float PopupInset = 60f;
        // The popup's art box is 120 units wide and starts 56 above the figures' feet.
        const float PopupArtHalfWidth = 60f;
        const float PopupArtAboveFeet = 56f;

        readonly float width;
        readonly float height;
        readonly float columnX;

        public float Unit { get; }

        public HomeLayout(float width, float height)
        {
            this.width = width;
            this.height = height;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box Title => At(HeaderInset, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);

        // The prison itself; a tall screen's spare height is split above and below it.
        public Box Block
        {
            get
            {
                float spare = height - (HeaderHeight + PrisonPlan.BlockHeight + FooterHeight) * Unit;
                return new Box(columnX, HeaderHeight * Unit + spare / 2f, PrisonPlan.BlockWidth * Unit, PrisonPlan.BlockHeight * Unit);
            }
        }

        // The board camera that puts the map's middle in the middle of the block; safe is the safe area's bottom left in screen pixels.
        public CameraFrame Camera(float screenWidth, float screenHeight, float safeX, float safeY)
        {
            float perCell = PrisonPlan.PixelsPerCell * Unit;
            Box block = Block;
            float x = safeX + block.X + block.W / 2f;
            float y = safeY + height - block.Y - block.H / 2f;
            return new CameraFrame(screenHeight / (2f * perCell), PrisonPlan.MapWidth / 2f + (screenWidth / 2f - x) / perCell,
                PrisonPlan.MapHeight / 2f + (screenHeight / 2f - y) / perCell);
        }

        // A name in the outer top corner of a cell.
        public Box Tag(int room, float textWidth)
        {
            float w = textWidth + 2f * TagPadding * Unit;
            float x = Block.X + PrisonPlan.CellX(room) * Unit;
            if (!PrisonPlan.OnTheLeft(room)) x += PrisonPlan.CellWidth * Unit - w;
            return new Box(x, InBlock(PrisonPlan.CellY(room)), w, TagHeight * Unit);
        }

        // Over the head of a player whose feet are at this place on the map.
        public Box You(float x, float y, float textWidth)
        {
            float w = textWidth + 2f * TagPadding * Unit;
            return new Box(Block.X + PrisonPlan.PixelX(x) * Unit - w / 2f, InBlock(PrisonPlan.PixelY(y) - YouAboveFeet), w, TagHeight * Unit);
        }

        float InBlock(float px) => Block.Y + (px - PrisonPlan.BlockY) * Unit;

        public Box Hint => Bottom(Side, ConceptWidth - 2f * Side, HintAboveBottom, HintHeight);

        // Escape first and widest, then the jobs, the escape kit and the shop.
        public Box Button(int i)
        {
            float share = (ConceptWidth - 2f * Side - (Buttons - 1) * ButtonGap) / (EscapeShare + Buttons - 1);
            float x = i == 0 ? Side : Side + EscapeShare * share + ButtonGap + (i - 1) * (share + ButtonGap);
            return Bottom(x, i == 0 ? EscapeShare * share : share, ButtonBottom + ButtonHeight, ButtonHeight);
        }

        // From the safe area's bottom up to here a finger presses a button, never the stick.
        public float ButtonsHeight => (ButtonBottom + ButtonHeight) * Unit;

        // The pieces of a button are measured from the button's own corner.
        public Box EscapeLabel => InButton(0, 62f, 70f);
        public Box EscapeLevel => InButton(0, 138f, 48f);
        public Box ButtonIcon => InButton(1, 28f, IconPixels);
        public Box ButtonLabel => InButton(1, 154f, 60f);

        // On a dim cover over the whole screen; the concept's place is measured from the middle of its 2400 pixels.
        public Box Popup => new Box(columnX + PopupX * Unit, (height - ConceptHeight * Unit) / 2f + PopupY * Unit, PopupWidth * Unit, PopupHeight * Unit);
        // The pieces of the popup are measured from its own corner.
        public Box PopupPicture => InPopup(260f, 50f, 420f, 400f);
        // A point of the picture's art, in art units from the feet's middle; the box has no size.
        public Box PopupArt(float x, float y) => new Box(PopupPicture.X + (PopupArtHalfWidth + x) * PopupArtUnit * Unit,
            PopupPicture.Y + (PopupArtAboveFeet + y) * PopupArtUnit * Unit, 0f, 0f);
        public Box PopupTitle => InPopup(PopupInset, 470f, PopupWidth - 2f * PopupInset, 80f);
        public Box PopupText => InPopup(PopupInset, 560f, PopupWidth - 2f * PopupInset, 156f);
        public Box PopupOk => InPopup(50f, 726f, PopupWidth - 100f, 130f);

        Box InPopup(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        Box InButton(int i, float y, float h)
        {
            float inset = 8f * Unit;
            return new Box(inset, y * Unit, Button(i).W - 2f * inset, h * Unit);
        }

        Box Bottom(float x, float w, float topAboveBottom, float h) => new Box(columnX + x * Unit, height - topAboveBottom * Unit, w * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
