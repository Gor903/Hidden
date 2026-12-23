using System;

namespace Hidden.Core
{
    // Grid walk (DDA), so a thin wall can never be skipped the way stepped sampling can.
    public static class GridRay
    {
        // Crossings this close together are one corner; sorting them by rounding noise would let two callers disagree.
        const double CornerSlack = 1e-3;

        // Distance along unitDir to the first blocked cell, or max if the way is clear.
        public static float Cast(GridMap map, Vec2 origin, Vec2 unitDir, float max)
        {
            int cx = (int)Math.Floor(origin.X);
            int cy = (int)Math.Floor(origin.Y);
            if (map.IsBlocked(new Cell(cx, cy))) return 0f;

            double dx = unitDir.X;
            double dy = unitDir.Y;
            int stepX = dx > 0 ? 1 : -1;
            int stepY = dy > 0 ? 1 : -1;
            double tDeltaX = dx == 0 ? double.PositiveInfinity : Math.Abs(1.0 / dx);
            double tDeltaY = dy == 0 ? double.PositiveInfinity : Math.Abs(1.0 / dy);
            double tMaxX = dx == 0 ? double.PositiveInfinity : ((dx > 0 ? cx + 1 - origin.X : origin.X - cx) * tDeltaX);
            double tMaxY = dy == 0 ? double.PositiveInfinity : ((dy > 0 ? cy + 1 - origin.Y : origin.Y - cy) * tDeltaY);

            while (true)
            {
                double t;
                if (Math.Abs(tMaxX - tMaxY) < CornerSlack && Math.Max(tMaxX, tMaxY) < max)
                {
                    // A grazed corner only blocks when both cells beside it do.
                    t = Math.Min(tMaxX, tMaxY);
                    if (map.IsBlocked(new Cell(cx + stepX, cy)) && map.IsBlocked(new Cell(cx, cy + stepY))) return (float)t;
                    cx += stepX;
                    cy += stepY;
                    tMaxX += tDeltaX;
                    tMaxY += tDeltaY;
                }
                else if (tMaxX < tMaxY)
                {
                    t = tMaxX;
                    cx += stepX;
                    tMaxX += tDeltaX;
                }
                else
                {
                    t = tMaxY;
                    cy += stepY;
                    tMaxY += tDeltaY;
                }
                if (t >= max) return max;
                if (map.IsBlocked(new Cell(cx, cy))) return (float)t;
            }
        }

        public static bool HasLine(GridMap map, Vec2 a, Vec2 b)
        {
            Vec2 d = b - a;
            float dist = d.Length;
            if (dist <= 0f) return !map.IsBlocked(Cell.Of(a));
            return Cast(map, a, d * (1f / dist), dist) >= dist;
        }
    }
}
