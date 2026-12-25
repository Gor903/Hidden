using System;

namespace Hidden.Core
{
    // Where a thrown thing comes down: it flies over everything, but only an open floor can take it.
    public static class Landing
    {
        // Keeps the landing clear of walls, so what lies there is not half inside one.
        const float WallGap = 0.3f;
        // The upper border of a cell already belongs to the next one.
        const float Edge = 1e-3f;

        // The aim itself, or the nearest open spot when it points into a wall, a crate or off the map.
        public static Vec2 Nearest(GridMap map, Vec2 aim)
        {
            Vec2 best = aim;
            float bestDistance = float.PositiveInfinity;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.IsBlocked(new Cell(x, y))) continue;
                    var point = new Vec2(
                        Into(aim.X, x, map.IsBlocked(new Cell(x - 1, y)), map.IsBlocked(new Cell(x + 1, y))),
                        Into(aim.Y, y, map.IsBlocked(new Cell(x, y - 1)), map.IsBlocked(new Cell(x, y + 1))));
                    float distance = Vec2.Distance(aim, point);
                    if (distance >= bestDistance) continue;
                    best = point;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // Clamps to a cell along one axis, with the gap only on a side that has a wall.
        static float Into(float value, int cell, bool wallBelow, bool wallAbove)
        {
            float low = cell + (wallBelow ? WallGap : 0f);
            float high = cell + 1 - (wallAbove ? WallGap : Edge);
            return Math.Max(low, Math.Min(high, value));
        }
    }
}
