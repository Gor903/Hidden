namespace Hidden.Game
{
    // The dishes: the washed plates in a row on the wall's shelf and the sink with the dirty one by the thumb.
    public sealed class DishesLayout : JobLayout
    {
        // The shelf is as long as this many plates.
        public const int MostPlates = 8;
        public const int MostSpots = 6;
        // Pixels per art unit.
        public const float PlateUnit = 7.5f;
        public const float RackUnit = 1.4f;
        public const float SpongeUnit = 5.6f;
        // A spot's drawing reaches this many art units from its middle.
        public const float SpotArtRadius = 20f;

        const float ShelfX = 60f;
        const float ShelfY = 960f;
        const float ShelfWidth = 960f;
        const float PlateX = 540f;
        const float PlateY = 1705f;

        readonly int plates;

        public DishesLayout(float width, float height, int plates) : base(width, height)
        {
            this.plates = plates;
        }

        public Box Shelf => At(ShelfX, ShelfY, ShelfWidth, 26f);
        // The middle of a washed plate, standing on the shelf.
        public Box Rack(int i) => Around(ShelfX + ShelfWidth / plates * (i + 0.5f), ShelfY - 56f, 112f, 112f);
        public Box Sink => Low(130f, 1290f, 820f, 835f);
        public Box Water => Low(160f, 1320f, 760f, 775f);
        public Box Plate => LowAround(PlateX, PlateY, 600f, 600f);
        // Where the sponge lies while no finger has it.
        public Box Sponge => LowAround(880f, 1380f, 0f, 0f);
    }
}
