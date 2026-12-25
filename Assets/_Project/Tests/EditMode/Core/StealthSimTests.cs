using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class StealthSimTests
    {
        const float Dt = 0.02f;

        static readonly StealthConfig Config = new StealthConfig();
        static readonly Vec2 Right = new Vec2(0.5f, 0f);
        static readonly Vec2 Up = new Vec2(0f, 0.5f);

        static readonly string[] Corridor =
        {
            "########################",
            "#......................#",
            "#P....................E#",
            "########################",
        };

        static EnemySpec OfficerAt(float x, float y, float facing) => new EnemySpec(EnemyKind.Patrol,
            new FixedPose(x, y, facing), Config.officer.View());

        static EnemySpec CameraAt(float x, float y, float facing) => new EnemySpec(EnemyKind.Camera,
            new FixedPose(x, y, facing), Config.camera.View());

        static StealthSim Sim(string[] map, params EnemySpec[] enemies) =>
            new StealthSim(new GeneratedLevel(1, GridMap.Parse(map), enemies, null, 1), Config);

        static void Run(StealthSim sim, Vec2 stick, float seconds)
        {
            int ticks = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < ticks; i++) sim.Tick(stick, Dt);
        }

        [Test]
        public void StartsPlaying_OnTheStartTile()
        {
            var sim = Sim(Corridor, OfficerAt(10.5f, 1.5f, 0f), CameraAt(20.5f, 1.5f, 0f));
            Assert.AreEqual(1.5f, sim.PlayerPosition.X);
            Assert.AreEqual(1.5f, sim.PlayerPosition.Y);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            Assert.AreEqual(Stance.Still, sim.Stance);
            Assert.AreEqual(1, sim.Officers.Count);
            Assert.AreEqual(1, sim.Cameras.Count);
        }

        [TestCase(0.2f, Stance.Sneak, 1.2f)]
        [TestCase(0.5f, Stance.Walk, 2.2f)]
        [TestCase(1f, Stance.Run, 3.6f)]
        [TestCase(3f, Stance.Run, 3.6f)]
        [TestCase(0.05f, Stance.Still, 0f)]
        public void PushDistance_PicksTheStanceAndSpeed(float push, Stance stance, float speed)
        {
            var sim = Sim(Corridor);
            Run(sim, new Vec2(push, 0f), 1f);
            Assert.AreEqual(stance, sim.Stance);
            Assert.AreEqual(1.5f + speed, sim.PlayerPosition.X, 1e-3f);
            Assert.AreEqual(1f, sim.Elapsed, 1e-3f);
        }

        [Test]
        public void Walls_StopThePlayer()
        {
            var sim = Sim(Corridor);
            Run(sim, new Vec2(-1f, 0f), 2f);
            Assert.AreEqual(1f + Config.move.radius, sim.PlayerPosition.X, 0.01f);
        }

        [Test]
        public void ReachingTheExit_Wins_AndFreezesEverything()
        {
            var sim = Sim(new[] { "######", "#P.E.#", "######" }, OfficerAt(4.5f, 1.5f, 0f));
            Run(sim, Right, 2f);
            Assert.AreEqual(Outcome.Won, sim.Outcome);
            Vec2 at = sim.PlayerPosition;
            float elapsed = sim.Elapsed;
            Run(sim, Right, 1f);
            Assert.AreEqual(at.X, sim.PlayerPosition.X);
            Assert.AreEqual(elapsed, sim.Elapsed);
            Assert.AreEqual(Outcome.Won, sim.Outcome);
        }

        [Test]
        public void TheExit_BeatsBeingCaughtOnTheSameTick()
        {
            // The officer stands just past the exit line and would catch on contact.
            var sim = Sim(new[] { "######", "#P.E.#", "######" }, OfficerAt(3.65f, 1.5f, 0f));
            Run(sim, new Vec2(1f, 0f), 0.4f);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            sim.Tick(new Vec2(1f, 0f), 0.05f);
            Assert.AreEqual(Outcome.Won, sim.Outcome);
        }

        [Test]
        public void StandingInTheFocus_GoesStraightToAlertThenShot()
        {
            var sim = Sim(Corridor, OfficerAt(4.5f, 1.5f, 180f));
            var states = new List<OfficerState>();
            for (int i = 0; i < 1000 && sim.Outcome == Outcome.Playing; i++)
            {
                sim.Tick(Vec2.Zero, Dt);
                OfficerState now = sim.Officers[0].State;
                if (states.Count == 0 || states[states.Count - 1] != now) states.Add(now);
            }
            CollectionAssert.AreEqual(new[] { OfficerState.Calm, OfficerState.Alert }, states);
            Assert.AreEqual(Outcome.Shot, sim.Outcome);
            float elapsed = sim.Elapsed;
            Assert.AreEqual(Config.officer.reactionSeconds + Config.officer.aimSeconds, elapsed, 3 * Dt);
            Run(sim, Right, 1f);
            Assert.AreEqual(1.5f, sim.PlayerPosition.X);
            Assert.AreEqual(elapsed, sim.Elapsed);
        }

        [Test]
        public void TheEnemy_SeesWhereThePlayerIsNow_NotWhereItWas()
        {
            // Range ends at x = 1.55; the first tick carries the player inside it.
            var sim = Sim(Corridor, OfficerAt(5.05f, 1.5f, 180f));
            sim.Tick(new Vec2(1f, 0f), Dt);
            Assert.Greater(sim.Officers[0].Suspicion, 0f);
        }

        static readonly string[] Shade =
        {
            "##########",
            "#Pss.....#",
            "##########",
        };

        [Test]
        public void StoppingInShadow_Hides()
        {
            var sim = Sim(Shade, OfficerAt(5.5f, 1.5f, 180f));
            Run(sim, Right, 0.46f);
            Assert.IsTrue(sim.InShadow);
            Assert.IsFalse(sim.Hidden);
            Run(sim, Vec2.Zero, 5f);
            Assert.IsTrue(sim.InShadow);
            Assert.IsTrue(sim.Hidden);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            Assert.AreEqual(OfficerState.Calm, sim.Officers[0].State);
        }

        [Test]
        public void MovingInShadow_HalvesTheRange()
        {
            // 2.3 to 2.6 cells away: outside half of 3.5, inside the full 3.5.
            var sim = Sim(Shade, OfficerAt(4.6f, 1.5f, 180f));
            Run(sim, new Vec2(1f, 0f), 0.16f);
            Assert.IsTrue(sim.InShadow);
            float before = sim.Officers[0].Suspicion;
            Run(sim, new Vec2(0.5f, 0f), 0.1f);
            Assert.Less(sim.Officers[0].Suspicion, before);
        }

        [Test]
        public void StandingStillInTheOpen_IsNotHidden()
        {
            var sim = Sim(Corridor);
            Run(sim, Vec2.Zero, 0.1f);
            Assert.IsFalse(sim.InShadow);
            Assert.IsFalse(sim.Hidden);
        }

        // The camera watches the start from x = 5; the officers face away in the upper lane.
        [TestCase(12.8f, true)]
        [TestCase(13.2f, false)]
        public void ACameraAlarm_ReachesOfficersWithinTheAlarmRadius(float officerX, bool alerted)
        {
            var sim = Sim(Corridor, CameraAt(5f, 1.5f, 180f), OfficerAt(officerX, 1.5f, 0f));
            Run(sim, Vec2.Zero, 0.76f);
            Assert.AreEqual(OfficerState.Calm, sim.Officers[0].State, "alarmed before the meter was full");
            Run(sim, Vec2.Zero, 0.08f);
            Assert.IsTrue(sim.Cameras[0].Alarmed);
            Assert.AreEqual(alerted ? OfficerState.Alert : OfficerState.Calm, sim.Officers[0].State);
        }

        [Test]
        public void AnAlertedOfficer_ComesToThePlayer()
        {
            var sim = Sim(Corridor, CameraAt(5f, 1.5f, 180f), OfficerAt(10.5f, 1.5f, 0f));
            Run(sim, Vec2.Zero, 6f);
            Assert.AreEqual(Outcome.Shot, sim.Outcome);
        }

        [Test]
        public void AHiddenPlayer_IsNeverShot_ButATouchStillCatches()
        {
            var sim = Sim(Shade, OfficerAt(6.5f, 1.5f, 180f));
            Run(sim, Right, 0.46f);
            sim.Officers[0].RaiseAlert(sim.PlayerPosition);
            for (int i = 0; i < 300 && sim.Outcome == Outcome.Playing; i++)
            {
                sim.Tick(Vec2.Zero, Dt);
                Assert.IsTrue(sim.Hidden);
                Assert.IsFalse(sim.Officers[0].Aiming);
            }
            Assert.AreEqual(Outcome.Caught, sim.Outcome);
        }

        [Test]
        public void RunningOutOfReachWhileHeAims_CancelsTheShot()
        {
            var sim = Sim(Corridor, OfficerAt(5.2f, 1.5f, 180f));
            while (sim.Officers[0].State != OfficerState.Alert) sim.Tick(Right, Dt);
            Run(sim, new Vec2(-1f, 0f), Config.officer.aimSeconds + 0.1f);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ATouch_BeatsAShotOnTheSameTick(bool shooterFirst)
        {
            var alone = Sim(Corridor, OfficerAt(3.5f, 1.5f, 180f));
            int shotAt = 0;
            while (alone.Outcome == Outcome.Playing)
            {
                alone.Tick(Vec2.Zero, Dt);
                shotAt++;
            }
            Assert.AreEqual(Outcome.Shot, alone.Outcome);

            // The second officer stands within reach with his back turned until that very tick.
            EnemySpec shooter = OfficerAt(3.5f, 1.5f, 180f);
            EnemySpec catcher = OfficerAt(2.15f, 1.5f, 0f);
            var sim = shooterFirst ? Sim(Corridor, shooter, catcher) : Sim(Corridor, catcher, shooter);
            for (int i = 1; i < shotAt; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            sim.Officers[shooterFirst ? 1 : 0].RaiseAlert(sim.PlayerPosition);
            sim.Tick(Vec2.Zero, Dt);
            Assert.IsTrue(sim.Officers[shooterFirst ? 0 : 1].Fired);
            Assert.AreEqual(Outcome.Caught, sim.Outcome);
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            var sim = Sim(Corridor, CameraAt(5f, 1.5f, 180f), OfficerAt(12.5f, 1.5f, 0f), OfficerAt(20.5f, 2.5f, 180f));
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 400; i++) sim.Tick(i % 20 < 10 ? Up : new Vec2(0f, -0.5f), Dt);
            });
            Assert.AreEqual(0L, bytes);
            Assert.AreEqual(Outcome.Shot, sim.Outcome, "the run did not reach an alarm, a chase and a shot");
        }

        static readonly string[] Hall =
        {
            "##########",
            "#P.......#",
            "##########",
        };

        [Test]
        public void AGuard_CanBeRobbed_OnlyFromBehind()
        {
            var away = Sim(Hall, OfficerAt(2.5f, 1.5f, 0f));
            var toward = Sim(Hall, OfficerAt(2.5f, 1.5f, 180f));
            Assert.IsTrue(away.CanRob(0, 1.2f));
            Assert.IsFalse(toward.CanRob(0, 1.2f));
        }

        [Test]
        public void AStoppedGuard_CanBeRobbed_FromTheFront()
        {
            var sim = Sim(Hall, OfficerAt(2.5f, 1.5f, 180f));
            Assert.IsFalse(sim.CanRob(0, 1.2f));
            Assert.AreEqual(0, sim.Shock(new ShockDef { rangeCells = 2.5f, seconds = 4f }));
            Assert.IsTrue(sim.CanRob(0, 1.2f));
            Assert.IsTrue(sim.Officers[0].Stopped);
        }

        [Test]
        public void ADownGuard_CanBeRobbed_AsHeIsOnlyStopped()
        {
            var sim = Sim(Hall, OfficerAt(2.5f, 1.5f, 180f));
            Assert.AreEqual(0, sim.Shoot(new GunDef { rangeCells = 5f, hearCells = 1f }));
            Assert.AreEqual(OfficerState.Down, sim.Officers[0].State);
            Assert.IsTrue(sim.CanRob(0, 1.2f));
        }

        [Test]
        public void NobodyIsRobbed_ThroughAWall()
        {
            var sim = Sim(new[] { "#####", "#P#.#", "#####" }, OfficerAt(3.5f, 1.5f, 0f));
            Assert.IsFalse(sim.CanRob(0, 3f));
        }

        [Test]
        public void NobodyIsRobbed_FromTooFar()
        {
            var sim = Sim(Hall, OfficerAt(3.5f, 1.5f, 0f));
            Assert.IsFalse(sim.CanRob(0, 1.2f));
            Assert.IsTrue(sim.CanRob(0, 2.2f));
        }

        [Test]
        public void ASuspiciousCamera_IsNotice()
        {
            var sim = Sim(Corridor, CameraAt(5f, 1.5f, 180f));
            Assert.IsFalse(sim.Noticed);
            for (int i = 0; i < 2000 && sim.Cameras[0].Suspicion < Config.suspicion.suspiciousAt; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.GreaterOrEqual(sim.Cameras[0].Suspicion, Config.suspicion.suspiciousAt);
            Assert.IsTrue(sim.Noticed);
        }

        [Test]
        public void AGuardWhoOnlyWonders_IsNotice()
        {
            var sim = Sim(Corridor, OfficerAt(10.5f, 1.5f, 0f));
            sim.Officers[0].Hear(new Vec2(12.5f, 1.5f));
            Assert.AreEqual(OfficerState.Suspicious, sim.Officers[0].State);
            Assert.IsTrue(sim.Noticed);
        }

        [Test]
        public void AnAlertGuard_IsNotice_ACalmOneIsNot()
        {
            var calm = Sim(Corridor, OfficerAt(10.5f, 1.5f, 0f));
            Run(calm, Vec2.Zero, 1f);
            Assert.IsFalse(calm.Noticed);

            var alert = Sim(Corridor, OfficerAt(4.5f, 1.5f, 180f));
            Run(alert, Vec2.Zero, 0.3f);
            Assert.IsTrue(alert.Noticed);
        }
    }
}
