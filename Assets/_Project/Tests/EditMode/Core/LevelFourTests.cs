using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Why nobody wins the fourth level without its items: first the parts that hold for every seed and every player, then attacks on real seeds.
    public class LevelFourTests
    {
        const int Seeds = 200;
        const int Throat = 3;
        const int Junction = 13;

        static readonly StealthConfig Config = FourProof.Config;

        static readonly LevelDef Def = LaterLevels.Four();
        static readonly GridMap Map = GridMap.Parse(Def.map);

        [Test]
        public void EverySeed_HasAWayWithTheItems_AndNoneWithout()
        {
            var solver = new RouteSolver(Map, Config);
            List<GeneratedLevel> levels = FourProof.Levels(Seeds);
            Assert.AreEqual(Seeds, levels.Count);
            foreach (GeneratedLevel level in levels)
            {
                Assert.IsFalse(solver.Solve(level.Enemies).Solvable, "seed " + level.Seed + " can be won without items");
                Assert.AreEqual(2, level.Plan.Actions.Count, "it uses both");
                Assert.IsTrue(level.Solution.Solvable);
            }
        }

        [Test]
        public void ThePlan_WorksThroughTheRunAndTheKit()
        {
            foreach (GeneratedLevel level in FourProof.Levels(50))
            {
                var store = new MemoryWardrobeStore { Text = "1|money=cash:0,bottle:1,jammer:1" };
                var save = new PlayerSave(store, FourProof.Economy());
                var run = new Run(level, Config, 3, new Kit(save, Def.needs), new LevelPay(save, Def, 3));
                IReadOnlyList<Cell> route = level.Solution.Route;
                float push = (Config.move.walkFrom + Config.move.runFrom) / 2f;
                int next = 0;
                for (int step = 0; step + 1 < route.Count; step++)
                {
                    for (; next < level.Plan.Actions.Count && level.Plan.Actions[next].Step == step; next++)
                    {
                        PlanAction action = level.Plan.Actions[next];
                        if (action.Item == KitItem.Jammer) Assert.IsTrue(run.Tap(1, out _));
                        else Assert.IsTrue(run.Throw(0, (action.Target.Center - run.Sim.PlayerPosition) * (1f / run.Kit.Economy.bottle.throwCells)));
                    }
                    for (int tick = 0; tick < 28; tick++) run.Tick((route[step + 1].Center - route[step].Center) * push, 1f / Config.move.walkSpeed / 28f);
                }
                Assert.AreEqual(Outcome.Won, run.Sim.Outcome, "seed " + level.Seed);
                Assert.IsTrue(run.Reward.Lines.Any(line => line.Kind == RewardKind.Unseen), "a bottle's noise does not spoil the reward");
                Assert.AreEqual(0, save.Owned(KitItem.Bottle) + save.Owned(KitItem.Jammer), "both are used up");
            }
        }

        // Without a noise a guard only walks his round or to where the player is or was, so this one stays north of him in the corridor.
        [Test]
        public void TheCorridor_IsStraightAndOneCellWide_FromADeadEnd_AndHoldsTheGuardsWholeRound()
        {
            Assert.AreEqual(Throat, Map.Start.X);
            Assert.IsTrue(Map.IsBlocked(new Cell(Throat, Map.Start.Y - 1)));
            for (int y = Map.Start.Y; y < Junction; y++)
            {
                Assert.IsFalse(Map.IsBlocked(new Cell(Throat, y)));
                Assert.IsTrue(Map.IsBlocked(new Cell(Throat - 1, y)) && Map.IsBlocked(new Cell(Throat + 1, y)), "row " + y);
            }
            EnemySlotDef throat = Def.slots[0];
            CollectionAssert.AreEqual(new[] { "Patrol" }, throat.allowed);
            foreach (RouteDef route in throat.routes)
                foreach (CellDef corner in route.corners)
                    Assert.IsTrue(corner.x == Throat && corner.y > Map.Start.Y && corner.y < Junction);
        }

        // Two who pass each other in one cell's width come within touch on some tick, however fast both run and however slow the phone.
        [Test]
        public void NobodyPassesAGuardInACorridorOneCellWide()
        {
            float aside = 2f * (0.5f - Config.move.radius);
            float fastestGuard = Math.Max(Config.officer.chaseSpeed, Math.Max(Config.officer.investigateSpeed, Config.officer.patrolSpeed * (1f + Config.generation.speedJitter)));
            float perTick = (Config.move.runSpeed + fastestGuard) * Config.move.maxTick;
            double nearest = Math.Sqrt(aside * aside + perTick * perTick / 4f);
            Assert.Less(nearest, Config.officer.contactDistance, "he feels him");
            Assert.Less(nearest, Config.officer.catchDistance, "and catches him on the same tick");
        }

        // Every pace, turn-back and wait over a fine grid, with every rounding in the player's favour.
        [Test]
        public void NobodyClimbsTheCorridorWithTheCamerasOn_WithoutAnAlarm()
        {
            const float Unit = 0.02f;
            const int Full = 240;
            const float Dt = 1f / 60f;
            int rows = (int)Math.Round((Junction - Map.Start.Y) / Unit);
            bool[][] low = Watched(Def.slots[2].mounts[0], rows, Unit);
            bool[][] high = Watched(Def.slots[3].mounts[0], rows, Unit);
            int fill = (int)Math.Floor(Dt / Config.suspicion.fillSeconds * Full + 1e-3);
            int drain = (int)Math.Ceiling(Dt / Config.suspicion.drainSeconds * Full);
            Assert.AreEqual(0.06f, Config.move.runSpeed * Dt, 1e-5f, "a run is three units a tick");
            Assert.LessOrEqual(Config.move.walkSpeed * Dt, 0.04f, "a walk is less than two");
            Assert.AreEqual(0.02f, Config.move.sneakSpeed * Dt, 1e-5f, "a sneak is one");
            var moves = new[] { new[] { 0, 1 }, new[] { 1, 0 }, new[] { -1, 0 }, new[] { 2, 1 }, new[] { -2, 1 }, new[] { 3, 1 }, new[] { -3, 1 } };

            var seen = new HashSet<long>();
            var open = new Queue<int[]>();
            open.Enqueue(new[] { (int)(0.5f / Unit), 0, 0 });
            int highest = 0;
            while (open.Count > 0)
            {
                int[] at = open.Dequeue();
                foreach (int[] move in moves)
                {
                    int y = at[0] + move[0];
                    if (y < (int)(Config.move.radius / Unit) || y >= rows) continue;
                    int a = low[move[1]][y] ? at[1] + fill : Math.Max(0, at[1] - drain);
                    int b = high[move[1]][y] ? at[2] + fill : Math.Max(0, at[2] - drain);
                    if (a >= Full || b >= Full || !seen.Add(((long)y * Full + a) * Full + b)) continue;
                    highest = Math.Max(highest, y);
                    open.Enqueue(new[] { y, a, b });
                }
            }
            Console.WriteLine("without an alarm nobody gets past y " + (Map.Start.Y + highest * Unit).ToString("F2") + " of " + Junction);
            Assert.Less(Map.Start.Y + highest * Unit, Junction - 2f);
        }

        // For sneaking and for anything louder: the heights where the camera sees him at every point across and at every turn of its swing.
        static bool[][] Watched(MountDef mount, int rows, float unit)
        {
            ViewCone cone = Config.camera.View().Focus;
            var watched = new[] { new bool[rows], new bool[rows] };
            float across = 0.5f - Config.move.radius;
            for (int stance = 0; stance < 2; stance++)
            {
                float range = MoveModel.RangeMultiplier(stance == 0 ? Stance.Sneak : Stance.Walk, false, Config.visibility);
                for (int y = 0; y < rows; y++)
                {
                    bool always = true;
                    for (int x = -4; x <= 4 && always; x++)
                        for (int turn = -6; turn <= 6 && always; turn++)
                        {
                            var pose = new Pose(new Vec2(mount.x, mount.y), mount.facing + mount.sweep * turn / 6f);
                            always = Vision.Sees(Map, pose, cone, new Vec2(Throat + 0.5f + across * x / 4f, Map.Start.Y + y * unit), range);
                        }
                    watched[stance][y] = always;
                }
            }
            return watched;
        }

        // An attack, not a proof: every landing place and every waiting time, then the fastest run there is.
        [Test]
        public void ABottleAlone_LosesEveryRace_ThatABottleAndAJammerCanWin()
        {
            List<Cell> way = FourProof.Way(Map);
            int won = 0;
            foreach (GeneratedLevel level in FourProof.Levels(3))
            {
                for (int y = 8; y < Map.Height; y++)
                {
                    for (int x = 0; x < Map.Width; x++)
                    {
                        var landing = new Cell(x, y);
                        if (Map.IsBlocked(landing)) continue;
                        for (float wait = 0f; wait < 9f; wait += 0.5f)
                        {
                            Assert.AreNotEqual(Outcome.Won, FourProof.Race(level, way, landing.Center, wait, jammer: false), "seed " + level.Seed + ", bottle at " + landing + ", wait " + wait);
                            if (FourProof.Race(level, way, landing.Center, wait, jammer: true) == Outcome.Won) won++;
                        }
                    }
                }
            }
            Console.WriteLine("the same races with the jammer: " + won + " won");
            Assert.Greater(won, 0, "the runner is too poor to prove anything");
        }
    }
}
