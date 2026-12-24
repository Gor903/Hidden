using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class RouteSolverTests
    {
        static readonly StealthConfig Config = new StealthConfig();
        static readonly EnemySpec[] Nobody = new EnemySpec[0];

        static readonly string[] Corridor =
        {
            "############",
            "#P........E#",
            "############",
        };

        sealed class Motion : ICalmMotion
        {
            readonly Func<float, Pose> pose;
            public Motion(Func<float, Pose> pose) { this.pose = pose; }
            public Pose PoseAt(float time) => pose(time);
        }

        static EnemySpec Camera(ICalmMotion motion) =>
            new EnemySpec(EnemyKind.Camera, motion, Config.camera.View());

        static EnemySpec Camera(float x, float y, float facing) => Camera(new FixedPose(x, y, facing));

        static EnemySpec OfficerAt(float x, float y, float facing) => new EnemySpec(EnemyKind.Patrol,
            new FixedPose(x, y, facing), Config.officer.View());

        static SolveResult Solve(string[] rows, params EnemySpec[] enemies) =>
            new RouteSolver(GridMap.Parse(rows), Config).Solve(enemies);

        static int Waits(SolveResult result)
        {
            int waits = 0;
            for (int i = 1; i < result.Route.Count; i++)
                if (result.Route[i] == result.Route[i - 1]) waits++;
            return waits;
        }

        static void AssertUnsolvable(SolveResult result)
        {
            Assert.IsFalse(result.Solvable);
            Assert.AreEqual(0, result.Route.Count);
        }

        [Test]
        public void EmptyMap_GivesTheShortestPath()
        {
            var rows = new[]
            {
                "#######",
                "#P....#",
                "#.###.#",
                "#....E#",
                "#######",
            };
            GridMap map = GridMap.Parse(rows);
            SolveResult result = Solve(rows);
            Assert.IsTrue(result.Solvable);
            Assert.AreEqual(7, result.Route.Count);
            Assert.AreEqual(map.Start, result.Route[0]);
            Assert.IsTrue(map.IsExit(result.Route[6]));
            Assert.AreEqual(6f / Config.move.walkSpeed, result.Seconds, 1e-4f);
            for (int i = 1; i < result.Route.Count; i++)
            {
                Assert.IsFalse(map.IsBlocked(result.Route[i]));
                Assert.AreEqual(1f, Vec2.Distance(result.Route[i - 1].Center, result.Route[i].Center), 1e-4f);
            }
        }

        [Test]
        public void TheNearestExit_IsUsed()
        {
            Assert.AreEqual(3, Solve(new[] { "########", "#E...P.E", "########" }).Route.Count);
        }

        [Test]
        public void BlockedExit_IsUnsolvable()
        {
            AssertUnsolvable(Solve(new[] { "######", "#P.#E#", "######" }));
        }

        [Test]
        public void AnExitBeyondTheHorizon_IsUnsolvable()
        {
            var brief = new StealthConfig();
            brief.solver.horizonSeconds = 3.9f;
            AssertUnsolvable(new RouteSolver(GridMap.Parse(Corridor), brief).Solve(Nobody));
            brief.solver.horizonSeconds = 4.2f;
            Assert.IsTrue(new RouteSolver(GridMap.Parse(Corridor), brief).Solve(Nobody).Solvable);
        }

        [Test]
        public void APermanentCameraOnTheOnlyCorridor_IsUnsolvable()
        {
            AssertUnsolvable(Solve(Corridor, Camera(9.5f, 1.5f, 180f)));
        }

        [Test]
        public void ACameraLookingAway_ChangesNothing()
        {
            Assert.AreEqual(10, Solve(Corridor, Camera(1.5f, 1.5f, 180f)).Route.Count);
        }

        [Test]
        public void ASweepingCamera_ForcesAWait()
        {
            // Watches the corridor for the first half of every 8 s, the wall for the other half.
            var blink = new Motion(t => new Pose(new Vec2(10.5f, 1.5f), t % 8f < 4f ? 180f : 0f));
            SolveResult result = Solve(Corridor, Camera(blink));
            Assert.IsTrue(result.Solvable);
            Assert.Greater(Waits(result), 0);
            Assert.Greater(result.Seconds, 9f / Config.move.walkSpeed);
        }

        [Test]
        public void TheSmoothSweep_IsTimedToo()
        {
            var map = new[]
            {
                "#######",
                "#.....#",
                "#.....#",
                "#.....#",
                "###.###",
                "#P...E#",
                "#######",
            };
            // Swings along the lower corridor through the gap; the player has to let it pass.
            SolveResult result = Solve(map, Camera(new CameraSweep(new Vec2(3.5f, 5.5f), -60f, 50f, 8f, 0.75f)));
            Assert.IsTrue(result.Solvable);
            Assert.Greater(Waits(result), 0);
            Assert.Greater(result.Seconds, Solve(map).Seconds);
        }

        // The camera looks straight down a side shaft whose floor cells sit a chosen distance from its lens.
        static bool CrossesAt(float distance)
        {
            var rows = new List<string> { "#######" };
            for (int i = 0; i < 9; i++) rows.Add("###.###");
            rows.Add("#P...E#");
            rows.Add("#######");
            return Solve(rows.ToArray(), Camera(3.5f, 1.5f + distance, -90f)).Solvable;
        }

        [TestCase(4.7f, false)]
        [TestCase(4.8f, true)]
        public void RangeIsPadded(float distance, bool solvable)
        {
            Assert.AreEqual(solvable, CrossesAt(distance));
        }

        [Test]
        public void AngleIsPadded()
        {
            // The half cone is 27.5 degrees and the pad 3.
            var solver = new RouteSolver(GridMap.Parse(new[] { "######", "#....#", "#P..E#", "######" }), Config);
            var watched = new Cell(1, 2);
            var at = new Vec2(4.5f, 1.5f);
            float toWatched = (watched.Center - at).AngleDegrees;
            Assert.IsFalse(solver.StaysUnseen(new[] { Camera(at.X, at.Y, toWatched + 29.5f) }, watched, 1f));
            Assert.IsTrue(solver.StaysUnseen(new[] { Camera(at.X, at.Y, toWatched + 31.5f) }, watched, 1f));
        }

        [Test]
        public void AFastTurnBetweenSamples_IsStillSeen()
        {
            // Swings 40 degrees either way every sample, so the watched cell is 60 degrees off every midpoint.
            float sample = 1f / Config.move.walkSpeed / Config.solver.samplesPerCell;
            var twitch = new Motion(t => new Pose(new Vec2(6.5f, 1.5f), 180f - 60f + ((int)Math.Round(t / sample) % 2 == 0 ? 40f : -40f)));
            var solver = new RouteSolver(GridMap.Parse(Corridor), Config);
            Assert.IsFalse(solver.StaysUnseen(new[] { Camera(twitch) }, new Cell(3, 1), 1f));
        }

        static readonly string[] Shaded =
        {
            "############",
            "#PssssssssE#",
            "############",
        };

        [Test]
        public void MovingBetweenShadowCells_HalvesTheRange()
        {
            Assert.IsTrue(SolveUnderLens("#Psssss.E#").Solvable);
            AssertUnsolvable(SolveUnderLens("#P......E#"));
        }

        // Half of 4.5 plus the 0.25 pad: the edge a moving player in shadow is seen at.
        [TestCase(2.45f, false)]
        [TestCase(2.55f, true)]
        public void TheShadedRange_IsHalvedThenPadded(float distance, bool solvable)
        {
            Assert.AreEqual(solvable, SolveUnderLens("#Psssss.E#", distance).Solvable);
        }

        [Test]
        public void AHalfShadedStep_CountsAsLit()
        {
            AssertUnsolvable(SolveUnderLens("#Pss.ss.E#"));
        }

        // A lens 4 cells above the middle of a corridor: beyond half range, within full range.
        static SolveResult SolveUnderLens(string corridor, float distance = 4f)
        {
            var rows = new[] { "##########", "####.#####", "####.#####", "####.#####", "####.#####", corridor, "##########" };
            return Solve(rows, Camera(4.5f, 1.5f + distance, -90f));
        }

        [Test]
        public void ShadowIsStillSeen_InsideHalfRange()
        {
            AssertUnsolvable(Solve(Shaded, Camera(9.5f, 1.5f, 180f)));
        }

        [Test]
        public void WaitingInShadow_IsInvisible_ButWaitingInTheOpenIsNot()
        {
            var solver = new RouteSolver(GridMap.Parse(Shaded), Config);
            var watcher = new[] { Camera(5.5f, 1.5f, 180f) };
            Assert.IsTrue(solver.StaysUnseen(watcher, new Cell(4, 1), 10f));
            Assert.IsFalse(solver.StaysUnseen(watcher, new Cell(1, 1), 10f));
        }

        [Test]
        public void AnOfficerInTheWay_CannotBeBrushedPast_EvenFromBehind()
        {
            AssertUnsolvable(Solve(Corridor, OfficerAt(5.5f, 1.5f, 0f)));
            AssertUnsolvable(Solve(Shaded, OfficerAt(5.5f, 1.5f, 0f)));
            // A wall camera has no body to bump into.
            Assert.IsTrue(Solve(Corridor, Camera(1.5f, 1.5f, 180f)).Solvable);
        }

        [Test]
        public void ContactIsPadded()
        {
            float edge = Config.officer.contactDistance + Config.solver.contactPad;
            var solver = new RouteSolver(GridMap.Parse(Corridor), Config);
            Assert.IsFalse(solver.StaysUnseen(new[] { OfficerAt(4.5f + edge - 0.01f, 1.5f, 0f) }, new Cell(4, 1), 1f));
            Assert.IsTrue(solver.StaysUnseen(new[] { OfficerAt(4.5f + edge + 0.01f, 1.5f, 0f) }, new Cell(4, 1), 1f));
        }

        // The officer faces along the corridor above; the watched cell is beside it, in the periphery only.
        [Test]
        public void ThePeriphery_IsSeenAndPadded()
        {
            var solver = new RouteSolver(GridMap.Parse(new[] { "######", "#....#", "#....#", "#....#", "#....#", "#P..E#", "######" }), Config);
            var watched = new Cell(1, 1);
            float edge = Config.officer.range + Config.solver.rangePad;
            Assert.IsFalse(solver.StaysUnseen(new[] { OfficerAt(1.5f, 1.5f + edge - 0.05f, 0f) }, watched, 1f));
            Assert.IsTrue(solver.StaysUnseen(new[] { OfficerAt(1.5f, 1.5f + edge + 0.05f, 0f) }, watched, 1f));
            float side = Config.officer.peripheralDegrees / 2f + Config.solver.anglePadDegrees;
            Assert.IsFalse(solver.StaysUnseen(new[] { OfficerAt(1.5f, 3f, -90f + side - 1f) }, watched, 1f));
            Assert.IsTrue(solver.StaysUnseen(new[] { OfficerAt(1.5f, 3f, -90f + side + 1f) }, watched, 1f));
        }

        // The officer stands over the corridor facing along it, so whoever passes below is in the periphery only.
        [TestCase("#Psssss.E#", true)]
        [TestCase("#P......E#", false)]
        public void ThePeriphery_ShrinksInShadow(string corridor, bool solvable)
        {
            float between = Config.officer.range * 0.8f;
            var rows = new[] { "##########", "####.#####", "####.#####", "####.#####", corridor, "##########" };
            Assert.AreEqual(solvable, Solve(rows, OfficerAt(4.5f, 1.5f + between, 0f)).Solvable);
        }

        [Test]
        public void StaysUnseen_LooksOnlyAsFarAsAsked()
        {
            var late = new Motion(t => new Pose(new Vec2(5.5f, 1.5f), t < 3.2f ? 0f : 180f));
            var solver = new RouteSolver(GridMap.Parse(Corridor), Config);
            Assert.IsTrue(solver.StaysUnseen(new[] { Camera(late) }, new Cell(1, 1), 3f));
            Assert.IsFalse(solver.StaysUnseen(new[] { Camera(late) }, new Cell(1, 1), 4f));
        }

        [Test]
        public void ASolverCanBeReused()
        {
            var solver = new RouteSolver(GridMap.Parse(Corridor), Config);
            var blink = new Motion(t => new Pose(new Vec2(10.5f, 1.5f), t % 8f < 4f ? 180f : 0f));
            SolveResult first = solver.Solve(new[] { Camera(blink) });
            Assert.IsFalse(solver.Solve(new[] { Camera(9.5f, 1.5f, 180f), OfficerAt(5.5f, 1.5f, 0f) }).Solvable);
            Assert.AreEqual(10, solver.Solve(Nobody).Route.Count);
            SolveResult again = solver.Solve(new[] { Camera(blink) });
            CollectionAssert.AreEqual(first.Route, again.Route);
            Assert.AreEqual(first.VisibilityTests, again.VisibilityTests);
            Assert.Greater(first.VisibilityTests, 0);
        }
    }
}
