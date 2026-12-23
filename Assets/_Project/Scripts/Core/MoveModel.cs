using System;

namespace Hidden.Core
{
    public static class MoveModel
    {
        // Eight halvings place the player within 1/256 of the contact point.
        const int BisectIterations = 8;

        public static Stance StanceOf(float magnitude, MoveConfig config)
        {
            if (magnitude < config.deadZone) return Stance.Still;
            if (magnitude < config.walkFrom) return Stance.Sneak;
            if (magnitude < config.runFrom) return Stance.Walk;
            return Stance.Run;
        }

        public static float SpeedOf(Stance stance, MoveConfig config)
        {
            switch (stance)
            {
                case Stance.Sneak: return config.sneakSpeed;
                case Stance.Walk: return config.walkSpeed;
                case Stance.Run: return config.runSpeed;
                default: return 0f;
            }
        }

        public static float RangeMultiplier(Stance stance, bool inShadow, VisibilityConfig config)
        {
            if (inShadow && stance == Stance.Still) return config.shadowStill;
            float m;
            switch (stance)
            {
                case Stance.Sneak: m = config.sneak; break;
                case Stance.Walk: m = config.walk; break;
                case Stance.Run: m = config.run; break;
                default: m = config.still; break;
            }
            return inShadow ? m * config.shadowMoving : m;
        }

        // Axis-separated so a diagonal push into a wall slides along it; sub-steps no longer than the radius cannot skip a wall.
        public static Vec2 Slide(GridMap map, Vec2 from, Vec2 delta, float radius)
        {
            float longest = Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y));
            int steps = Math.Max(1, (int)Math.Ceiling(longest / radius));
            float sx = delta.X / steps;
            float sy = delta.Y / steps;
            float x = from.X;
            float y = from.Y;
            for (int i = 0; i < steps; i++)
            {
                x = Advance(map, x, y, sx, radius, true);
                y = Advance(map, x, y, sy, radius, false);
            }
            return new Vec2(x, y);
        }

        // Moves along one axis, stopping where the circle first touches a blocked cell.
        static float Advance(GridMap map, float x, float y, float step, float radius, bool alongX)
        {
            if (step == 0f) return alongX ? x : y;
            float start = alongX ? x : y;
            if (!Overlaps(map, alongX ? start + step : x, alongX ? y : start + step, radius)) return start + step;
            float free = 0f;
            float blocked = 1f;
            for (int i = 0; i < BisectIterations; i++)
            {
                float mid = (free + blocked) * 0.5f;
                float p = start + step * mid;
                if (Overlaps(map, alongX ? p : x, alongX ? y : p, radius)) blocked = mid;
                else free = mid;
            }
            return start + step * free;
        }

        static bool Overlaps(GridMap map, float x, float y, float radius)
        {
            int x0 = (int)Math.Floor(x - radius);
            int x1 = (int)Math.Floor(x + radius);
            int y0 = (int)Math.Floor(y - radius);
            int y1 = (int)Math.Floor(y + radius);
            for (int cy = y0; cy <= y1; cy++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!map.IsBlocked(new Cell(cx, cy))) continue;
                    float nx = Math.Max(cx, Math.Min(x, cx + 1));
                    float ny = Math.Max(cy, Math.Min(y, cy + 1));
                    float dx = x - nx;
                    float dy = y - ny;
                    if (dx * dx + dy * dy < radius * radius) return true;
                }
            }
            return false;
        }
    }
}
