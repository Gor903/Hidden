using System;

namespace Hidden.Core
{
    // Spots that go away by rubbing over them; lengths are the concept's pixels.
    public sealed class RubSpots
    {
        // Phones round differently, and what is left by rounding must not keep a spot alive.
        const float Trace = 1e-4f;

        readonly Vec2[] places;
        readonly float[] radii;
        // The share of each spot still there.
        readonly float[] left;
        readonly float reach;
        readonly float passes;

        public int Total => places.Length;
        public int Gone { get; private set; }

        // It takes so many strokes straight across a spot to remove it, whatever its size; the reach is the tool's radius.
        public RubSpots(Vec2[] places, float[] radii, float reach, float passes)
        {
            if (places.Length < 1 || radii.Length != places.Length || !(reach > 0f) || !(passes > 0f)) throw new ArgumentException("Rubbing needs spots, a reach and passes.");
            this.places = places;
            this.radii = radii;
            this.reach = reach;
            this.passes = passes;
            left = new float[places.Length];
            for (int i = 0; i < left.Length; i++) left[i] = 1f;
        }

        public Vec2 At(int spot) => places[spot];

        public float Radius(int spot) => radii[spot];

        public float Left(int spot) => left[spot];

        // The tool moved along that line, however few frames it took.
        public void Rub(Vec2 from, Vec2 to)
        {
            for (int i = 0; i < places.Length; i++)
            {
                if (left[i] <= 0f) continue;
                float radius = radii[i] + reach;
                float rubbed = Inside(from, to, places[i], radius);
                if (rubbed <= 0f) continue;
                left[i] -= rubbed / (2f * radius * passes);
                if (left[i] > Trace) continue;
                left[i] = 0f;
                Gone++;
            }
        }

        // How much of a line lies in a circle.
        static float Inside(Vec2 from, Vec2 to, Vec2 middle, float radius)
        {
            Vec2 way = to - from;
            float length = way.Length;
            if (length <= 0f) return 0f;
            Vec2 back = from - middle;
            // Where along the line the circle's middle is nearest, and how far the line is from it there.
            float nearest = -(back.X * way.X + back.Y * way.Y) / length;
            float apart = back.X * back.X + back.Y * back.Y - nearest * nearest;
            float half = radius * radius - apart;
            if (half <= 0f) return 0f;
            half = (float)Math.Sqrt(half);
            return Math.Max(0f, Math.Min(length, nearest + half) - Math.Max(0f, nearest - half));
        }
    }
}
