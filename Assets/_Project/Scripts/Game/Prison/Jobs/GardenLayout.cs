namespace Hidden.Game
{
    // The garden: three rows of three pots, the first on the wall's ledge and two by the thumb.
    public sealed class GardenLayout : JobLayout
    {
        public const int Columns = 3;
        public const int MostPlants = 9;
        // Pixels per art unit.
        public const float PlantUnit = 5.6f;
        public const float CanUnit = 6f;
        public const float DropsUnit = 5f;
        // A plant hangs its leaves once this share of the longest time is all it has.
        public const float ThirstyShare = 0.25f;
        // The drops fall this far, so many times a second.
        public const float DropsFall = 46f;
        public const float DropsPerSecond = 3f;

        const float CellWidth = 330f;
        const float CellHeight = 412f;
        const float CellX = 45f;
        const float WallRowY = 780f;
        const float LowRowsY = 1296f;
        const float CardGap = 8f;
        const float BarInset = 30f;
        const float BarHeight = 26f;
        const float MoistY = 18f;
        const float FootY = 362f;
        const float WaterY = 370f;

        public GardenLayout(float width, float height) : base(width, height)
        {
        }

        public Box Cell(int i) => Part(i, 0f, 0f, CellWidth, CellHeight);
        // One card for each plant, so nobody reads a bar as the neighbour's.
        public Box Card(int i) => Part(i, CardGap, CardGap / 2f, CellWidth - 2f * CardGap, CellHeight - CardGap);
        // The time a plant still has, over it.
        public Box Moist(int i) => Part(i, BarInset, MoistY, CellWidth - 2f * BarInset, BarHeight);
        // The water it has got, under it.
        public Box Water(int i) => Part(i, BarInset, WaterY, CellWidth - 2f * BarInset, BarHeight);
        // The middle of the pot's foot.
        public Box Foot(int i) => Part(i, CellWidth / 2f, FootY, 0f, 0f);
        public Box Window => At(300f, 565f, 0f, 0f);
        // Where the can stands while no finger has it, by its spout.
        public Box Can => At(640f, 640f, 0f, 0f);

        // The plant under a point, or -1 between them.
        public int PlantAt(float x, float y, int plants)
        {
            for (int i = 0; i < plants; i++)
            {
                Box cell = Cell(i);
                if (x >= cell.X && x < cell.Right && y >= cell.Y && y < cell.Bottom) return i;
            }
            return -1;
        }

        Box Part(int i, float x, float y, float w, float h)
        {
            int row = i / Columns;
            x += CellX + i % Columns * CellWidth;
            return row == 0 ? At(x, WallRowY + y, w, h) : Low(x, LowRowsY + (row - 1) * CellHeight + y, w, h);
        }
    }
}
