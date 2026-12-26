namespace Hidden.Game
{
    // Cleaning: windows and a bucket at the wall, and the whole floor for the mop.
    public sealed class CleaningLayout : JobLayout
    {
        public const int Windows = 2;
        // Pixels per art unit.
        public const float WindowUnit = 7f;
        public const float BucketUnit = 5f;
        public const float MopUnit = 6f;
        public const float SpotArtRadius = 20f;

        public CleaningLayout(float width, float height) : base(width, height)
        {
        }

        public Box Window(int i) => Around(300f + 480f * i, 610f, 0f, 0f);
        // Its pivot is the middle of its foot, on the ledge.
        public Box Bucket => At(540f, WallBottom, 0f, 0f);
        public Box Floor => Low(60f, 1280f, 960f, 840f);
        // Where the mop's head rests while no finger has it.
        public Box Mop => At(760f, WallBottom - 40f, 0f, 0f);
    }
}
