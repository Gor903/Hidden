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
        // The prisoner right across the corridor from the player's own cell.
        const int AcrossRoom = 1;
        const int FirstLetterTicks = 600;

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

        // Calls the first officer over and steps up to him once he aims, since he shoots from further than the electroshock reaches.
        public static bool MeetOfficer(GameController controller, int shockSlot, int maxTicks, float dt)
        {
            StealthSim sim = controller.Sim;
            Officer officer = sim.Officers[0];
            officer.RaiseAlert(sim.PlayerPosition);
            for (int i = 0; i < maxTicks && sim.Outcome == Outcome.Playing; i++)
            {
                if (controller.Run.Target(shockSlot) >= 0) return true;
                Vec2 toOfficer = officer.Pose.Position - sim.PlayerPosition;
                controller.Advance(officer.Aiming ? toOfficer * (RunPush / toOfficer.Length) : Vec2.Zero, dt);
            }
            return false;
        }

        // Runs along the grid after the first officer until the tapped item would reach him; false once he notices.
        public static bool CatchUp(GameController controller, int slot, int maxTicks, float dt)
        {
            StealthSim sim = controller.Sim;
            GridMap map = controller.Level.Map;
            Officer officer = sim.Officers[0];
            var path = new List<Cell>();
            var scratch = new GridPath.Scratch(map);
            for (int i = 0; i < maxTicks && officer.State == OfficerState.Calm && sim.Outcome == Outcome.Playing; i++)
            {
                if (controller.Run.Target(slot) >= 0) return true;
                Vec2 at = sim.PlayerPosition;
                Vec2 goal = officer.Pose.Position;
                if (GridPath.Find(map, Cell.Of(at), Cell.Of(goal), path, scratch) && path.Count > 2) goal = path[1].Center;
                Vec2 toGoal = goal - at;
                controller.Advance(toGoal * (RunPush / toGoal.Length), dt);
            }
            return false;
        }

        // Runs along the grid after the first guard until he has been robbed; false once he notices, or the ticks run out.
        public static bool Rob(GameController controller, int maxTicks, float dt)
        {
            StealthSim sim = controller.Sim;
            GridMap map = controller.Level.Map;
            Officer officer = sim.Officers[0];
            var path = new List<Cell>();
            var scratch = new GridPath.Scratch(map);
            for (int i = 0; i < maxTicks && officer.State == OfficerState.Calm && sim.Outcome == Outcome.Playing; i++)
            {
                if (controller.Run.Loot.Thefts > 0) return true;
                Vec2 at = sim.PlayerPosition;
                Vec2 goal = officer.Pose.Position;
                if (GridPath.Find(map, Cell.Of(at), Cell.Of(goal), path, scratch) && path.Count > 2) goal = path[1].Center;
                Vec2 toGoal = goal - at;
                controller.Advance(toGoal * (RunPush / toGoal.Length), dt);
            }
            return controller.Run.Loot.Thefts > 0;
        }

        // Rebinds the prison with the first seed whose first request is the prisoner across from his own cell, and waits until it is made; false when none is.
        public static bool AskFirst(GameController controller, int seeds, float dt)
        {
            HomeController home = controller.Home;
            for (int seed = 1; seed <= seeds; seed++)
            {
                home.Bind(controller.Save, new UnknownDay(), (ulong)seed, controller.ListFor(controller.Save));
                home.Open();
                for (int i = 0; i < FirstLetterTicks && home.Sim.Letters.Count == 0; i++) controller.HomeAdvance(Vec2.Zero, dt);
                if (!home.Sim.Letters.Open(AcrossRoom)) continue;
                // Every letter was a laundry once; a bubble is one only when it says so now.
                home.Sim.Letters.Ask(AcrossRoom, LetterKind.Job, job: JobCatalogue.Laundry);
                return true;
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
