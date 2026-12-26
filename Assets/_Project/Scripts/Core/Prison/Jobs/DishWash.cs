using System;

namespace Hidden.Core
{
    // The dishes: plates come one by one and every spot is rubbed off, before the time runs out.
    public sealed class DishWash : JobTask
    {
        // Where the spots lie, from the plate's middle.
        const float NearestSpot = 0.4f;
        const float FurthestSpot = 0.7f;
        // Every spot has a slice of the plate to itself and lies this far from the slice's middle at most, as a share of the slice.
        const float Aside = 0.2f;
        public const float PlateRadius = 300f;

        readonly RubSpots[] plates;
        readonly float limit;

        public override int Total => plates.Length;
        public override int ClockSeconds => (int)Math.Ceiling(Math.Max(0f, limit - Seconds));
        // The plate in the sink; the last one stays there.
        public RubSpots Plate => plates[Math.Min(Count, plates.Length - 1)];

        public DishWash(DishesConfig config, ulong seed)
        {
            if (config.plates < 1 || !(config.seconds > 0f)) throw new ArgumentException("The dishes need a plate and some time.");
            limit = config.seconds;
            var rng = new Rng(seed);
            plates = new RubSpots[config.plates];
            for (int i = 0; i < plates.Length; i++) plates[i] = Dirty(config, rng);
        }

        static RubSpots Dirty(DishesConfig config, Rng rng)
        {
            var places = new Vec2[config.spots];
            var radii = new float[config.spots];
            double turn = rng.NextDouble();
            for (int i = 0; i < places.Length; i++)
            {
                double angle = 2.0 * Math.PI * (turn + (i + rng.Range(-Aside, Aside)) / places.Length);
                float far = rng.Range(NearestSpot, FurthestSpot) * PlateRadius;
                places[i] = new Vec2((float)Math.Cos(angle) * far, (float)Math.Sin(angle) * far);
                radii[i] = rng.Range(config.spotMin, config.spotMax);
            }
            return new RubSpots(places, radii, config.reach, config.passes);
        }

        // The sponge moved, measured from the plate's middle; true when that finished the plate.
        public bool Rub(Vec2 from, Vec2 to)
        {
            if (Over) return false;
            RubSpots plate = Plate;
            plate.Rub(from, to);
            if (plate.Gone < plate.Total) return false;
            Count++;
            return true;
        }

        protected override void Advance(float dt)
        {
            if (Seconds >= limit) TimeUp = true;
        }
    }
}
