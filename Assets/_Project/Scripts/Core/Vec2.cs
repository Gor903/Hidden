using System;

namespace Hidden.Core
{
    // World space: one unit per cell, y up, origin at the bottom-left corner of cell (0,0).
    public readonly struct Vec2
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2 Zero => new Vec2(0f, 0f);

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;

        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) => new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        // Counter-clockwise from +x, in degrees.
        public float AngleDegrees => (float)(Math.Atan2(Y, X) * 180.0 / Math.PI);

        public static Vec2 FromDegrees(float degrees)
        {
            double r = degrees * Math.PI / 180.0;
            return new Vec2((float)Math.Cos(r), (float)Math.Sin(r));
        }

        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}
