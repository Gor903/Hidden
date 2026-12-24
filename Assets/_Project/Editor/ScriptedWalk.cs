using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;

namespace Hidden.Editor
{
    // Steers the player along a grid path with scripted stick pushes, for the frame capture and the tests that have no thumb.
    public static class ScriptedWalk
    {
        const float RunPush = 1f;
        const float CreepPush = 0.5f;
        const float CreepWithin = 1f;
        const float ArrivedDistance = 0.1f;

        // False when the attempt ended, the target cannot be reached, or the ticks ran out first.
        public static bool WalkTo(GameController controller, Cell target, int maxTicks, float dt)
        {
            var path = new List<Cell>();
            var scratch = new GridPath.Scratch(controller.Level.Map);
            for (int i = 0; i < maxTicks; i++)
            {
                StealthSim sim = controller.Sim;
                Vec2 at = sim.PlayerPosition;
                Vec2 goal = target.Center;
                if (Vec2.Distance(at, goal) < ArrivedDistance) return true;
                if (sim.Outcome != Outcome.Playing) return sim.Outcome == Outcome.Won && controller.Level.Map.IsExit(target);

                Cell here = Cell.Of(at);
                if (here != target)
                {
                    if (!GridPath.Find(controller.Level.Map, here, target, path, scratch)) return false;
                    goal = path[1].Center;
                }
                Vec2 toGoal = goal - at;
                float push = Vec2.Distance(at, target.Center) < CreepWithin ? CreepPush : RunPush;
                controller.Advance(toGoal * (push / toGoal.Length), dt);
            }
            return false;
        }

        public static bool TryNearestShadow(GridMap map, Cell from, out Cell nearest)
        {
            nearest = from;
            int best = int.MaxValue;
            var path = new List<Cell>();
            var scratch = new GridPath.Scratch(map);
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (!map.IsShadow(cell) || !GridPath.Find(map, from, cell, path, scratch) || path.Count >= best) continue;
                    best = path.Count;
                    nearest = cell;
                }
            }
            return best != int.MaxValue;
        }
    }
}
