using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Smoke, the jammer, the knife and the gun in the sim and through a run.
    public class EscapeItemTests
    {
        const float Dt = 0.02f;
        const float Eps = 1e-3f;

        static readonly StealthConfig Config = new StealthConfig();
        static readonly EconomyDef Economy = TestEconomy.Def();

        static readonly string[] Room =
        {
            "################",
            "#..............#",
            "#......##......#",
            "#......##......#",
            "#P............E#",
            "################",
        };

        static EnemySpec Guard(float x, float y, float facing) => new EnemySpec(EnemyKind.Patrol, new FixedPose(x, y, facing), Config.officer.View());

        static EnemySpec Camera(float x, float y, float facing) => new EnemySpec(EnemyKind.Camera, new FixedPose(x, y, facing), Config.camera.View());

        static GeneratedLevel Level(params EnemySpec[] enemies) => new GeneratedLevel(1, GridMap.Parse(Room), enemies, null, 1);

        static StealthSim Sim(params EnemySpec[] enemies) => new StealthSim(Level(enemies), Config);

        static void Wait(StealthSim sim, float seconds)
        {
            for (int i = 0; i < (int)Math.Round(seconds / Dt); i++) sim.Tick(Vec2.Zero, Dt);
        }

        static Run Carrying(string money, out MemoryWardrobeStore store, params EnemySpec[] enemies)
        {
            store = new MemoryWardrobeStore { Text = "1|money=" + money };
            return new Run(Level(enemies), Config, 3, new Kit(new PlayerSave(store, Economy)));
        }

        static void LoseALife(Run run)
        {
            StealthSim first = run.Sim;
            for (int i = 0; i < 2000 && run.Sim == first; i++) run.Tick(Vec2.Zero, Dt);
            Assert.AreNotSame(first, run.Sim, "the setup needs a lost life");
        }

        // Smoke

        [Test]
        public void ASmokeCan_MakesItsCloudWhenItLands_ForItsTime_AndQuietly()
        {
            StealthSim sim = Sim(Guard(5.5f, 1.5f, 0f));
            Assert.IsTrue(sim.ThrowSmoke(new Vec2(1f, 0f), Economy.smoke));
            Assert.AreEqual(KitItem.Smoke, sim.Flights[0].Item);
            Assert.AreEqual(1.5f + Economy.smoke.throwCells, sim.Flights[0].To.X, Eps, "its own, shorter throw");
            Assert.AreEqual(0, sim.Smoke.Clouds.Count);
            while (sim.Flights[0].Flying) sim.Tick(Vec2.Zero, Dt);

            Assert.AreEqual(1, sim.Smoke.Clouds.Count);
            Assert.AreEqual(Economy.smoke.widthCells / 2f, sim.Smoke.Clouds[0].Radius, Eps);
            Assert.AreEqual(OfficerState.Calm, sim.Officers[0].State, "nobody hears it");
            int ticks = 0;
            while (sim.Smoke.Clouds[0].Thick && ticks++ < 1000) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(Economy.smoke.seconds, ticks * Dt, 1.5f * Dt);
        }

        [Test]
        public void Smoke_HidesThePlayerFromAGuard_UntilItClears()
        {
            StealthSim sim = Sim(Guard(4.6f, 1.5f, 180f));
            sim.Smoke.Add(new Vec2(3f, 1.5f), 0.8f, 2f);
            Wait(sim, 1.9f);
            Assert.AreEqual(OfficerState.Calm, sim.Officers[0].State);
            Assert.AreEqual(0f, sim.Officers[0].Suspicion);
            Wait(sim, 0.5f);
            Assert.AreEqual(OfficerState.Alert, sim.Officers[0].State);
        }

        [Test]
        public void Smoke_HidesThePlayerFromACamera()
        {
            StealthSim sim = Sim(Camera(5f, 1.5f, 180f));
            sim.Smoke.Add(new Vec2(3f, 1.5f), 0.8f, 2f);
            Wait(sim, 1.9f);
            Assert.AreEqual(0f, sim.Cameras[0].Suspicion);
            Wait(sim, 0.5f);
            Assert.Greater(sim.Cameras[0].Suspicion, 0f);
        }

        [Test]
        public void AnAimingGuard_WhoLosesSightInSmoke_PutsTheGunDown()
        {
            StealthSim sim = Sim(Guard(4.8f, 1.5f, 180f));
            Officer guard = sim.Officers[0];
            for (int i = 0; i < 100 && !guard.Aiming; i++) sim.Tick(Vec2.Zero, Dt);
            Wait(sim, 0.4f);
            Assert.IsTrue(guard.Aiming);
            sim.Smoke.Add(sim.PlayerPosition, 0.8f, 5f);
            sim.Tick(Vec2.Zero, Dt);
            Assert.IsFalse(guard.Aiming);
            Assert.AreEqual(OfficerState.Alert, guard.State);
            for (int i = 0; i < 300 && sim.Outcome == Outcome.Playing; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(Outcome.Caught, sim.Outcome, "but he walks in, and a touch still works in smoke");
        }

        [Test]
        public void ThePlayersOwnItems_WorkThroughSmoke()
        {
            StealthSim sim = Sim(Guard(3.4f, 1.5f, 0f));
            sim.Smoke.Add(new Vec2(2.5f, 1.5f), 0.8f, 5f);
            Assert.AreEqual(0, sim.ShockTarget(Economy.shock));
            Assert.AreEqual(0, sim.GunTarget(Economy.gun));
        }

        // Jammer

        [Test]
        public void TheJammer_BlindsEveryCameraAtOnce_AndTheSweepGoesOn()
        {
            var sweep = new CameraSweep(new Vec2(4.5f, 1.5f), 180f, 20f, 6f, 0f);
            var spec = new EnemySpec(EnemyKind.Camera, sweep, Config.camera.View());
            StealthSim sim = Sim(spec, Camera(12.5f, 1.5f, 180f), Guard(12.5f, 4.5f, 0f));
            for (int i = 0; i < 200 && !sim.Cameras[0].Alarmed; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.IsTrue(sim.Cameras[0].Alarmed, "the setup needs an alarm");

            Assert.IsTrue(sim.CanJam);
            Assert.IsTrue(sim.Jam(Economy.jammer));
            Assert.IsTrue(sim.Jammed);
            Assert.AreEqual(1f, sim.JamLeft, Eps);
            Assert.AreEqual(0f, sim.Cameras[0].Suspicion, "its meter clears at once");
            Assert.IsFalse(sim.CanJam);
            Assert.IsFalse(sim.Jam(Economy.jammer), "one at a time");

            float from = sim.Elapsed;
            while (sim.Jammed)
            {
                sim.Tick(Vec2.Zero, Dt);
                Assert.AreEqual(sweep.PoseAt(sim.Elapsed).Facing, sim.Cameras[0].Pose.Facing, 0.05f);
                Assert.AreEqual(0f, sim.Cameras[0].Suspicion);
            }
            Assert.AreEqual(Outcome.Playing, sim.Outcome, "the setup needs the guard far off");
            Assert.AreEqual(Economy.jammer.seconds, sim.Elapsed - from, 1.5f * Dt);
            sim.Tick(Vec2.Zero, Dt);
            Assert.Greater(sim.Cameras[0].Suspicion, 0f, "and it sees again");
        }

        [Test]
        public void TheJammer_IsNotWasted()
        {
            Assert.IsFalse(Sim(Guard(12.5f, 4.5f, 0f)).CanJam, "no camera");
            Run run = Carrying("cash:0,jammer:2,take:jammer", out MemoryWardrobeStore store, Camera(12.5f, 1.5f, 0f));
            Assert.IsTrue(run.CanTap(0));
            Assert.IsTrue(run.Tap(0, out int guard));
            Assert.AreEqual(-1, guard);
            Assert.AreEqual(1, store.Saves);
            Assert.IsFalse(run.CanTap(0));
            Assert.IsFalse(run.Tap(0, out _), "already off");
            Assert.AreEqual(1, run.Kit.Left(0));
            Assert.AreEqual(1, store.Saves);
        }

        // Knife

        [TestCase(0f, 0)]
        [TestCase(79f, 0)]
        [TestCase(-79f, 0)]
        [TestCase(81f, -1)]
        [TestCase(-81f, -1)]
        [TestCase(180f, -1)]
        public void TheKnife_WorksOnlyOutsideBothZones(float facing, int target)
        {
            // Facing 0 is straight away from the player, and his zones end 100 degrees either side of it.
            Assert.AreEqual(target, Sim(Guard(2.2f, 1.5f, facing)).KnifeTarget(Economy.knife));
        }

        [Test]
        public void TheKnife_NeedsReachAndAClearLine()
        {
            float reach = Economy.knife.rangeCells;
            Assert.AreEqual(0, Sim(Guard(1.5f + reach - 0.01f, 1.5f, 0f)).KnifeTarget(Economy.knife));
            Assert.AreEqual(-1, Sim(Guard(1.5f + reach + 0.01f, 1.5f, 0f)).KnifeTarget(Economy.knife));
            var walled = new StealthSim(new GeneratedLevel(1, GridMap.Parse(new[] { "#####", "#P#E#", "#...#", "#####" }), new[] { Guard(3.2f, 2.5f, 0f) }, null, 1), Config);
            Assert.AreEqual(-1, walled.KnifeTarget(new KnifeDef { rangeCells = 3f, seconds = 1f }), "a wall between them");
        }

        // The band between where he feels the player and where the knife reaches, at the shipped shape of one cell.
        [TestCase(0.5f, 20)]
        [TestCase(1f, 8)]
        public void WalkingUpBehindAWalkingGuard_LeavesTimeForTheKnife(float push, int leastTicks)
        {
            var knife = new KnifeDef { rangeCells = 1f, seconds = 10f };
            var loop = new[] { new Vec2(3.5f, 1.5f), new Vec2(13.5f, 1.5f) };
            var patrol = new PatrolSchedule(loop, Config.officer.patrolSpeed, 0.5f, Config.officer.turnSpeed, 0f);
            StealthSim sim = Sim(new EnemySpec(EnemyKind.Patrol, patrol, Config.officer.View()));
            const float frame = 1f / 60f;
            int ready = 0;
            for (int i = 0; i < 600 && sim.Officers[0].State == OfficerState.Calm; i++)
            {
                if (sim.KnifeTarget(knife) >= 0) ready++;
                sim.Tick(new Vec2(push, 0f), frame);
            }
            Assert.GreaterOrEqual(ready, leastTicks);
        }

        [Test]
        public void AHeldGuard_IsHarmlessBesideThePlayer_ThenSearchesTheSpot()
        {
            StealthSim sim = Sim(Guard(2.2f, 1.5f, 0f));
            Officer guard = sim.Officers[0];
            Assert.AreEqual(0, sim.Knife(Economy.knife));
            Assert.AreEqual(OfficerState.Held, guard.State);
            Assert.IsTrue(guard.Stopped);
            Assert.AreEqual(1f, guard.StopLeft, Eps);

            for (int i = 0; i < 20; i++) sim.Tick(new Vec2(0.5f, 0f), Dt);
            Assert.Less(Vec2.Distance(sim.PlayerPosition, guard.Pose.Position), Config.officer.contactDistance, "the setup needs a touch");
            guard.RaiseAlert(sim.PlayerPosition);
            sim.MakeNoise(sim.PlayerPosition, 20f);
            Wait(sim, 2f);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            Assert.AreEqual(OfficerState.Held, guard.State);
            Assert.AreEqual(0f, guard.Suspicion);

            // Off to the far side, out of his sight, before the time is up.
            for (int i = 0; i < 120; i++) sim.Tick(new Vec2(1f, 0f), Dt);
            int ticks = 0;
            while (guard.State == OfficerState.Held && ticks++ < 1000) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(OfficerState.Suspicious, guard.State);
            Assert.AreEqual(Economy.knife.seconds, sim.Elapsed, 2f * Dt);
        }

        // Gun

        [Test]
        public void TheGun_PutsTheNearestDown_AndTheOtherComesToThePlaceItWasFiredFrom()
        {
            StealthSim sim = Sim(Guard(6.5f, 1.5f, 0f), Guard(13.5f, 4.5f, 0f));
            Vec2 fired = sim.PlayerPosition;
            Assert.AreEqual(0, sim.Shoot(Economy.gun));
            Officer down = sim.Officers[0];
            Assert.AreEqual(OfficerState.Down, down.State);
            Assert.AreEqual(0f, down.StopLeft, "no countdown");
            Assert.AreEqual(OfficerState.Suspicious, sim.Officers[1].State);

            float nearest = float.MaxValue;
            for (int i = 0; i < 500 && sim.Outcome == Outcome.Playing; i++)
            {
                sim.Tick(Vec2.Zero, Dt);
                nearest = Math.Min(nearest, Vec2.Distance(sim.Officers[1].Pose.Position, fired));
            }
            Assert.Less(nearest, 3.6f, "he comes until he sees the shooter");
            Assert.AreEqual(OfficerState.Down, down.State);
            Assert.AreEqual(6.5f, down.Pose.Position.X, Eps);
        }

        [Test]
        public void TheGunshot_LeavesAGuardOnAlertAlone()
        {
            StealthSim sim = Sim(Guard(6.5f, 1.5f, 0f), Guard(13.5f, 4.5f, 0f));
            sim.Officers[1].RaiseAlert(new Vec2(12.5f, 4.5f));
            sim.Shoot(Economy.gun);
            Assert.AreEqual(OfficerState.Alert, sim.Officers[1].State);
        }

        [Test]
        public void TheGun_NeedsAClearLineAndItsRange()
        {
            Assert.AreEqual(-1, Sim(Guard(13.5f, 4.5f, 0f)).GunTarget(Economy.gun), "the inner wall is in the way");
            Assert.AreEqual(-1, Sim(Guard(14.2f, 1.5f, 0f)).GunTarget(Economy.gun), "too far");
            Assert.AreEqual(0, Sim(Guard(13.4f, 1.5f, 0f)).GunTarget(Economy.gun));
        }

        [Test]
        public void ADownGuard_StaysDown_WhateverHappens()
        {
            StealthSim sim = Sim(Guard(2.2f, 1.5f, 180f));
            Officer guard = sim.Officers[0];
            sim.Shoot(Economy.gun);
            guard.Freeze(0.1f, Vec2.Zero);
            guard.Hold(0.1f, Vec2.Zero);
            guard.RaiseAlert(sim.PlayerPosition);
            guard.Hear(sim.PlayerPosition);
            Wait(sim, 20f);
            Assert.AreEqual(OfficerState.Down, guard.State);
            Assert.AreEqual(Outcome.Playing, sim.Outcome, "he neither shoots nor catches");
            Assert.AreEqual(-1, sim.GunTarget(Economy.gun));
            Assert.AreEqual(-1, sim.ShockTarget(Economy.shock));
            Assert.AreEqual(-1, sim.KnifeTarget(Economy.knife));
        }

        [Test]
        public void AStoppedGuard_CanOnlyBeShot_AndAnActiveOneGoesFirst()
        {
            StealthSim sim = Sim(Guard(2.2f, 1.5f, 0f), Guard(6.5f, 1.5f, 0f));
            sim.Knife(Economy.knife);
            Assert.AreEqual(-1, sim.KnifeTarget(Economy.knife), "held already");
            Assert.AreEqual(-1, sim.ShockTarget(Economy.shock), "held already");
            Assert.AreEqual(1, sim.Shoot(Economy.gun), "the far one can still do harm");
            Assert.AreEqual(OfficerState.Held, sim.Officers[0].State, "and the held one hears nothing");
            Assert.AreEqual(0, sim.Shoot(Economy.gun));
            Assert.AreEqual(OfficerState.Down, sim.Officers[0].State);

            StealthSim frozen = Sim(Guard(2.2f, 1.5f, 0f));
            frozen.Shock(Economy.shock);
            Assert.AreEqual(-1, frozen.KnifeTarget(Economy.knife), "frozen already");
            Assert.AreEqual(0, frozen.Shoot(Economy.gun));
        }

        // Through a run

        [Test]
        public void ADownGuard_IsStillDownAfterALostLife_AndUpAgainInANewTry()
        {
            Run run = Carrying("cash:0,gun:1,take:gun", out _, Guard(3.5f, 1.5f, 90f), Guard(4.8f, 1.5f, 180f));
            Assert.IsTrue(run.Tap(0, out int guard));
            Assert.AreEqual(0, guard);
            Pose fell = run.Sim.Officers[0].Pose;
            LoseALife(run);
            Assert.AreEqual(OfficerState.Down, run.Sim.Officers[0].State);
            Assert.AreEqual(fell.Position.X, run.Sim.Officers[0].Pose.Position.X);
            Assert.AreEqual(fell.Facing, run.Sim.Officers[0].Pose.Facing);
            Assert.AreNotEqual(OfficerState.Down, run.Sim.Officers[1].State);
            LoseALife(run);
            Assert.AreEqual(OfficerState.Down, run.Sim.Officers[0].State, "and after the second");

            Assert.AreEqual(OfficerState.Calm, new Run(run.Level, Config, 3).Sim.Officers[0].State);
        }

        [Test]
        public void SmokeJamAndHold_EndWithTheLife()
        {
            Run run = Carrying("cash:0,jammer:1,smoke:1,take:jammer.smoke", out _, Guard(2.2f, 1.5f, 0f), Guard(4.2f, 3.3f, 214f), Camera(14.5f, 1.5f, 0f));
            run.Sim.Knife(new KnifeDef { rangeCells = 1f, seconds = 60f });
            Assert.IsTrue(run.Tap(1, out _));
            Assert.IsTrue(run.Throw(0, new Vec2(0f, 0.1f)));
            LoseALife(run);
            Assert.AreEqual(0, run.Sim.Smoke.Clouds.Count);
            Assert.IsFalse(run.Sim.Jammed);
            Assert.AreEqual(OfficerState.Calm, run.Sim.Officers[0].State);
            Assert.AreEqual(0, run.Kit.Left(0));
        }

        [TestCase("knife", 2.2f)]
        [TestCase("gun", 6f)]
        public void ATap_SpendsTheItemInOneWrite_AndOnlyWhenItWorked(string id, float x)
        {
            Run far = Carrying("cash:0," + id + ":1,take:" + id, out MemoryWardrobeStore kept, Guard(13.5f, 4.5f, 0f));
            Assert.IsFalse(far.CanTap(0) || far.Tap(0, out _));
            Assert.AreEqual(0, kept.Saves);

            Run near = Carrying("cash:0," + id + ":1,take:" + id, out MemoryWardrobeStore spent, Guard(x, 1.5f, 0f));
            Assert.IsTrue(near.CanTap(0));
            Assert.IsTrue(near.Tap(0, out int guard));
            Assert.AreEqual(0, guard);
            Assert.AreEqual(1, spent.Saves);
            Assert.AreEqual(0, near.Kit.Left(0));
            Assert.IsFalse(near.CanTap(0), "used up");
        }

        [Test]
        public void EachThrownItem_AimsAsFarAsItsOwnThrow()
        {
            Run run = Carrying("cash:0,bottle:1,smoke:1,take:bottle.smoke", out _);
            Assert.AreEqual(1.5f + Economy.bottle.throwCells, run.ThrowLanding(0, new Vec2(1f, 0f)).X, Eps);
            Assert.AreEqual(1.5f + Economy.smoke.throwCells, run.ThrowLanding(1, new Vec2(1f, 0f)).X, Eps);
            Assert.IsTrue(run.Throw(1, new Vec2(1f, 0f)));
            Assert.AreEqual(KitItem.Smoke, run.Sim.Flights[0].Item);
            Assert.AreEqual(1, run.Kit.Left(0));
        }

        [Test]
        public void ATickWithEveryItemInPlay_DoesNotAllocate()
        {
            Run run = Carrying("cash:0,jammer:1,smoke:2,take:jammer.smoke", out _, Guard(2.2f, 1.5f, 0f), Guard(12.5f, 4.5f, 0f), Camera(14.5f, 1.5f, 0f));
            run.Sim.Knife(Economy.knife);
            run.Throw(0, new Vec2(0f, 0.1f));
            run.Tap(1, out _);
            for (int i = 0; i < 30; i++) run.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(1, run.Sim.Smoke.Clouds.Count, "the setup needs a cloud");
            var outline = new Vec2[49];
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 200; i++)
                {
                    run.Tick(Vec2.Zero, Dt);
                    run.ThrowLanding(0, new Vec2(0.5f, 0.5f));
                    run.CanTap(0);
                    run.CanTap(1);
                    Vision.Outline(run.Level.Map, run.Sim.Officers[1].Pose, Config.officer.View().Focus, outline, run.Sim.Smoke);
                }
            });
            Assert.AreEqual(0L, bytes);
        }
    }
}
