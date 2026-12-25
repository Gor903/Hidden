using System;
using Hidden.Core;

namespace Hidden.Game
{
    // The mesh of a dashed line round a rounded box, y up from the box's middle; it starts after the top left corner and runs clockwise.
    public sealed class DashedFrame
    {
        public const int PiecesPerDash = 4;
        const int Sides = 4;

        readonly float halfWidth;
        readonly float halfHeight;
        readonly float radius;
        readonly float halfStroke;
        readonly float straightX;
        readonly float straightY;
        readonly float quarter;
        readonly float length;

        public int Dashes { get; }
        // Per cross section the outer point, then the inner one; a dash has PiecesPerDash + 1 of them.
        public Vec2[] Points { get; }
        public int[] Triangles { get; }

        // The size is the outside of the line; the radius belongs to the middle of the line.
        public DashedFrame(float width, float height, float radius, float stroke, float dash, float gap)
        {
            if (stroke <= 0f || dash <= 0f || gap < 0f || radius < 0f) throw new ArgumentException("A dashed frame needs a line, dashes and no negative gap.");
            halfWidth = (width - stroke) / 2f;
            halfHeight = (height - stroke) / 2f;
            if (radius > Math.Min(halfWidth, halfHeight)) throw new ArgumentException("The corner does not fit in the frame.");
            this.radius = radius;
            halfStroke = stroke / 2f;
            straightX = halfWidth - radius;
            straightY = halfHeight - radius;
            quarter = (float)Math.PI * radius / 2f;
            length = 4f * (straightX + straightY) + Sides * quarter;
            Dashes = (int)Math.Ceiling(length / (dash + gap));
            Points = new Vec2[Dashes * (PiecesPerDash + 1) * 2];
            Triangles = new int[Dashes * PiecesPerDash * 6];
            for (int d = 0; d < Dashes; d++)
            {
                float start = d * (dash + gap);
                float piece = Math.Min(dash, length - start) / PiecesPerDash;
                int first = d * (PiecesPerDash + 1) * 2;
                for (int k = 0; k <= PiecesPerDash; k++)
                {
                    Vec2 middle = At(start + k * piece, out Vec2 outward);
                    Points[first + 2 * k] = middle + outward * halfStroke;
                    Points[first + 2 * k + 1] = middle - outward * halfStroke;
                }
                for (int k = 0; k < PiecesPerDash; k++)
                {
                    int o = first + 2 * k;
                    int t = (d * PiecesPerDash + k) * 6;
                    Triangles[t] = o;
                    Triangles[t + 1] = o + 2;
                    Triangles[t + 2] = o + 1;
                    Triangles[t + 3] = o + 2;
                    Triangles[t + 4] = o + 3;
                    Triangles[t + 5] = o + 1;
                }
            }
        }

        // The point on the line s along it, and the way out from the box there.
        Vec2 At(float s, out Vec2 outward)
        {
            for (int side = 0; side < Sides; side++)
            {
                float straight = 2f * (side % 2 == 0 ? straightX : straightY);
                if (s <= straight) return Straight(side, s, out outward);
                s -= straight;
                if (s <= quarter) return Corner(side, s, out outward);
                s -= quarter;
            }
            return Corner(Sides - 1, quarter, out outward);
        }

        // Top, right, bottom and left, each going clockwise.
        Vec2 Straight(int side, float s, out Vec2 outward)
        {
            switch (side)
            {
                case 0:
                    outward = new Vec2(0f, 1f);
                    return new Vec2(-straightX + s, halfHeight);
                case 1:
                    outward = new Vec2(1f, 0f);
                    return new Vec2(halfWidth, straightY - s);
                case 2:
                    outward = new Vec2(0f, -1f);
                    return new Vec2(straightX - s, -halfHeight);
                default:
                    outward = new Vec2(-1f, 0f);
                    return new Vec2(-halfWidth, -straightY + s);
            }
        }

        // The corner that follows a side: top right, bottom right, bottom left, top left.
        Vec2 Corner(int side, float s, out Vec2 outward)
        {
            float angle = (float)Math.PI / 2f * (1 - side) - s / radius;
            outward = new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle));
            float cx = side < 2 ? straightX : -straightX;
            float cy = side == 0 || side == 3 ? straightY : -straightY;
            return new Vec2(cx, cy) + outward * radius;
        }
    }
}
