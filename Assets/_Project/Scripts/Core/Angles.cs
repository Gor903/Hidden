using System;

namespace Hidden.Core
{
    // Degrees, counter-clockwise from +x; results land in (-180, 180].
    public static class Angles
    {
        public static float Wrap(float degrees)
        {
            double d = degrees % 360.0;
            if (d > 180.0) d -= 360.0;
            else if (d <= -180.0) d += 360.0;
            return (float)d;
        }

        public static float Delta(float from, float to) => Wrap(to - from);

        public static float MoveTowards(float from, float to, float maxStep)
        {
            float delta = Delta(from, to);
            if (Math.Abs(delta) <= maxStep) return Wrap(to);
            return Wrap(from + Math.Sign(delta) * maxStep);
        }
    }
}
