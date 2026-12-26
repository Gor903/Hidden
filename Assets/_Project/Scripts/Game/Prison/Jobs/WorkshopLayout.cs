namespace Hidden.Game
{
    // The workshop: the press with the last stamped plate on the wall and the plates in four rows by the thumb.
    public sealed class WorkshopLayout : JobLayout
    {
        public const int Columns = 3;
        public const int MostPlates = 12;
        public const float NumberFont = 88f;
        public const float SampleFont = 150f;
        // Pixels per art unit.
        public const float PlateUnit = 5f;
        public const float SampleUnit = 8f;
        public const float PressUnit = 6f;
        // A wrong plate shakes this wide for this long.
        public const float ShakeWidth = 16f;
        public const float ShakeSeconds = 0.4f;
        public const float ShakeTurns = 3f;
        // The tick's pivot, as shares of a plate from its middle.
        public const float TickAcross = 0.4f;
        public const float TickUp = 0.34f;

        const float PlatePitchX = 330f;
        const float PlatePitchY = 208f;

        public WorkshopLayout(float width, float height) : base(width, height)
        {
        }

        public Box Plate(int i) => Low(60f + i % Columns * PlatePitchX, 1290f + i / Columns * PlatePitchY, 300f, 160f);
        // The bed the last plate lies on.
        public Box Bed => At(250f, 1080f, 580f, 112f);
        public Box Sample => Around(540f, 936f, 480f, 256f);
        // The press's head by the middle of its lower edge, up and on the plate.
        public Box HeadUp => Around(540f, 700f, 0f, 0f);
        public Box HeadDown => Around(540f, 830f, 0f, 0f);
    }
}
