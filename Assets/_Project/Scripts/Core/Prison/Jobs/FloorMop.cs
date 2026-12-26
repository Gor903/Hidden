using System;

namespace Hidden.Core
{
    // Cleaning: one floor with spots all over it, and no hurry.
    public sealed class FloorMop : JobTask
    {
        public const float Width = 960f;
        public const float Height = 840f;
        const int Columns = 3;
        const int Rows = 4;
        // The floor is cut into this many fields with at most one spot in each, so none cover each other.
        public const int MostSpots = Columns * Rows;

        // How many looks the spots have.
        public const int Kinds = 3;

        readonly int[] kinds;

        public RubSpots Spots { get; }
        public override int Total => Spots.Total;

        public FloorMop(CleaningConfig config, ulong seed)
        {
            const float fieldWidth = Width / Columns, fieldHeight = Height / Rows;
            if (config.spots < 1 || config.spots > MostSpots || config.spotMax * 2f > fieldHeight) throw new ArgumentException("The floor has room for 1 to " + MostSpots + " small spots.");
            var rng = new Rng(seed);
            var fields = new int[MostSpots];
            for (int i = 0; i < fields.Length; i++) fields[i] = i;
            rng.Shuffle(fields);
            var places = new Vec2[config.spots];
            var radii = new float[config.spots];
            kinds = new int[config.spots];
            for (int i = 0; i < places.Length; i++)
            {
                float radius = radii[i] = rng.Range(config.spotMin, config.spotMax);
                float x = rng.Range(radius, fieldWidth - radius);
                float y = rng.Range(radius, fieldHeight - radius);
                places[i] = new Vec2(fields[i] % Columns * fieldWidth + x, fields[i] / Columns * fieldHeight + y);
                kinds[i] = i % Kinds;
            }
            Spots = new RubSpots(places, radii, config.reach, config.passes);
        }

        public int KindOf(int spot) => kinds[spot];

        // The mop moved, measured from the floor's top left corner.
        public void Rub(Vec2 from, Vec2 to)
        {
            Spots.Rub(from, to);
            Count = Spots.Gone;
        }
    }
}
