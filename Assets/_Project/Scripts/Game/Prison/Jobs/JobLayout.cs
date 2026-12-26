using System;

namespace Hidden.Game
{
    // What every job's screen shares, y down from the top left in the concept's 1080x2400 pixels: the wall hangs from the top and the lower part stands on the bottom, near the thumb.
    public abstract class JobLayout
    {
        public const float TitleFont = 68f;
        public const float PayFont = 60f;
        public const float CountFont = 46f;
        public const float LabelFont = 42f;
        public const float HintFont = 44f;
        public const float ButtonFont = 60f;

        public const float FrameStroke = 8f;
        public const float FrameRadius = 20f;
        public const float FrameDash = 22f;
        public const float FrameGap = 16f;

        protected const float ConceptWidth = 1080f;
        protected const float ConceptHeight = 2400f;
        protected const float WallBottom = 1192f;
        const float MinTap = 120f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 480f;
        const float PayWidth = 380f;
        const float CountX = 60f;
        const float CountY = 230f;
        const float CountHeight = 70f;
        const float LedgeBottom = 1232f;

        readonly float width;
        readonly float height;
        readonly float columnX;
        readonly float tap;

        public float Unit { get; }

        protected JobLayout(float width, float height)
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
        public Box Count => At(CountX, CountY, 640f, CountHeight);
        public Box Seconds => At(ConceptWidth - CountX - 300f, CountY, 300f, CountHeight);
        public Box Bar => At(CountX, 330f, ConceptWidth - 2f * CountX, 34f);
        // Everything between the bar and the hint, for a tool that may be picked up anywhere.
        public Box Play => new Box(0f, Bar.Bottom, width, Hint.Y - Bar.Bottom);
        public Box Hint => Low(60f, 2160f, 960f, 170f);
        // Takes the hint's place once the job is over.
        public Box Finish => Low(60f, 2184f, 960f, 146f);

        // A place across the concept's width, from 0 to 1, for a point of the screen.
        protected float Across(float x) => (x - columnX) / Unit / ConceptWidth;

        // A band across the whole screen, however wide it is.
        protected Box Band(float y, float h) => new Box(0f, y * Unit, width, h * Unit);

        protected Box Around(float x, float y, float w, float h) => At(x - w / 2f, y - h / 2f, w, h);

        protected Box LowAround(float x, float y, float w, float h) => Low(x - w / 2f, y - h / 2f, w, h);

        protected Box Low(float x, float y, float w, float h) => new Box(columnX + x * Unit, height - (ConceptHeight - y) * Unit, w * Unit, h * Unit);

        protected Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);

        // The dashed frame's box round another, its line half outside.
        protected Box Framed(Box box)
        {
            float half = FrameStroke / 2f * Unit;
            return new Box(box.X - half, box.Y - half, box.W + 2f * half, box.H + 2f * half);
        }
    }
}
