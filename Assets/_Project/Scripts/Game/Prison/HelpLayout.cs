namespace Hidden.Game
{
    // The screen of a prisoner who misses something.
    public sealed class HelpLayout : TalkLayout
    {
        public const float RowFont = 42f;
        public const float PayFont = 52f;
        public const float PayBillHeight = 48f;
        public const float IconPixels = 110f;
        public const float IconArtUnits = 48f;
        public const float PropUnit = 4f;
        public const float NearTurn = -20f;
        public const float FarTurn = 46f;

        const float Pad = 30f;
        const float FindHeight = 158f;
        const float PayHeight = 113f;
        const float TextX = 166f;
        const float PayWidth = 300f;

        public HelpLayout(float width, float height) : base(width, height, 940f, 180f, 942f, 8f, 1130f, 252f) { }

        public Box Window => At(220f, 385f, 0f, 0f);
        public Box TableTop => At(700f, 700f, 340f, 40f);
        public Box Table => At(720f, 740f, 300f, 170f);
        // Where the lowest point of his own thing stands.
        public Box PropFoot => At(890f, 700f, 0f, 0f);

        public Box Find => At(Side, 1496f, Inner, FindHeight);
        public Box FindIcon => Inside(Pad, (FindHeight - IconPixels) / 2f, IconPixels, IconPixels);
        public Box FindText => Inside(TextX, 0f, Inner - TextX - Pad, FindHeight);
        public Box Pay => At(Side, 1670f, Inner, PayHeight);
        public Box PayText => Inside(Pad, 0f, Inner - 3f * Pad - PayWidth, PayHeight);
        public Box PayAmount => Inside(Inner - Pad - PayWidth, 0f, PayWidth, PayHeight);

        public Box Take => Button(240f);
        public Box Later => Button(70f);
    }
}
