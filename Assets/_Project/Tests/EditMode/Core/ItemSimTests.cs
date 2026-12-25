using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Noise, the bottle and the electroshock in the sim and through a run.
    public class ItemSimTests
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

        [Test]
        public void Noise_SendsACalmGuardToLook_ThenHomeAgain()
        {
            StealthSim sim = Sim(Guard(12.5f, 4.5f, 0f));
            Officer guard = sim.Officers[0];
            var spot = new Vec2(10.5f, 1.5f);

            sim.MakeNoise(spot, 5f);

            Assert.AreEqual(OfficerState.Suspicious, guard.State);
            Assert.AreEqual(Config.suspicion.suspiciousAt, guard.Suspicion, Eps);
            float nearest = float.MaxValue;
            for (int i = 0; i < 2000 && guard.State != OfficerState.Calm; i++)
            {
                sim.Tick(Vec2.Zero, Dt);
                nearest = Math.Min(nearest, Vec2.Distance(guard.Pose.Position, spot));
            }
            Assert.Less(nearest, 0.05f, "he walks right up to it");
            Assert.AreEqual(OfficerState.Calm, guard.State);
            Assert.AreEqual(12.5f, guard.Pose.Position.X, Eps);
        }

        [Test]
        public void Noise_OutOfHearing_ChangesNothing()
        {
            StealthSim sim = Sim(Guard(12.5f, 4.5f, 0f));
            sim.MakeNoise(new Vec2(1.5f, 4.5f), 10.9f);
            Assert.AreEqual(OfficerState.Calm, sim.Officers[0].State);
            sim.MakeNoise(new Vec2(1.5f, 4.5f), 11.1f);
            Assert.AreEqual(OfficerState.Suspicious, sim.Officers[0].State);
        }

        [Test]
        public void Noise_DoesNotDistractAGuardOnAlert_NorSpoilHisAim()
        {
            StealthSim sim = Sim(Guard(4.5f, 1.5f, 180f));
            Officer guard = sim.Officers[0];
            for (int i = 0; i < 100 && !guard.Aiming; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.IsTrue(guard.Aiming);

            sim.MakeNoise(new Vec2(6.5f, 4.5f), 9f);
            Assert.AreEqual(OfficerState.Alert, guard.State, "before his eyes could bring it back");
            sim.Tick(Vec2.Zero, Dt);

            Assert.AreEqual(OfficerState.Alert, guard.State);
            Assert.IsTrue(guard.Aiming);
        }

        [Test]
        public void SeeingThePlayer_BeatsTheNoise()
        {
            StealthSim sim = Sim(Guard(4.5f, 1.5f, 180f));
            sim.MakeNoise(new Vec2(10.5f, 4.5f), 20f);
            Wait(sim, 0.4f);
            Vec2 toPlayer = sim.PlayerPosition - sim.Officers[0].Pose.Position;
            Assert.Less(Math.Abs(Angles.Delta(sim.Officers[0].Pose.Facing, toPlayer.AngleDegrees)), 5f);
        }

        [Test]
        public void ABottle_IsHeardWhenItLands_NotBefore()
        {
            StealthSim sim = Sim(Guard(12.5f, 4.5f, 0f));
            Assert.IsTrue(sim.ThrowBottle(new Vec2(0.8f, 0f), Economy.bottle));
            Flight flight = sim.Flights[0];
            Assert.AreEqual(9.5f, flight.To.X, Eps);

            Wait(sim, 0.7f);
            Assert.IsTrue(flight.Flying);
            Assert.AreEqual(OfficerState.Calm, sim.Officers[0].State);

            Wait(sim, 0.2f);
            Assert.IsFalse(flight.Flying);
            Assert.AreEqual(1, flight.Landings);
            Assert.AreEqual(OfficerState.Suspicious, sim.Officers[0].State);
        }

        [Test]
        public void AShortThrow_StillTakesAMoment_AndAFlightIsReused()
        {
            StealthSim sim = Sim();
            sim.ThrowBottle(new Vec2(0.1f, 0f), Economy.bottle);
            Wait(sim, 0.2f);
            Assert.IsTrue(sim.Flights[0].Flying);
            sim.ThrowBottle(new Vec2(0f, 0.1f), Economy.bottle);
            Assert.AreEqual(2, sim.Flights.Count, "two in the air");
            Wait(sim, 0.5f);
            sim.ThrowBottle(new Vec2(0.2f, 0f), Economy.bottle);
            Assert.AreEqual(2, sim.Flights.Count);
        }

        [Test]
        public void TheAim_IsAShareOfTheFullThrow_AndNeverMore()
        {
            StealthSim sim = Sim();
            Assert.AreEqual(6.5f, sim.ThrowLanding(new Vec2(0.5f, 0f), Economy.bottle.throwCells).X, Eps);
            Assert.AreEqual(11.5f, sim.ThrowLanding(new Vec2(7f, 0f), Economy.bottle.throwCells).X, Eps);
        }

        // Into the inner wall, its far half, the outer wall and far off the map.
        [TestCase(7.4f, 3.2f)]
        [TestCase(8.7f, 2.6f)]
        [TestCase(15.6f, 4.5f)]
        [TestCase(40f, -9f)]
        [TestCase(5.5f, 2.5f)]
        public void ALanding_IsAlwaysOnOpenFloor_ClearOfTheWalls(float x, float y)
        {
            GridMap map = GridMap.Parse(Room);
            Vec2 spot = Landing.Nearest(map, new Vec2(x, y));

            Assert.IsFalse(map.IsBlocked(Cell.Of(spot)));
            foreach (float side in new[] { -0.29f, 0.29f })
            {
                Assert.IsFalse(map.IsBlocked(Cell.Of(spot + new Vec2(side, 0f))));
                Assert.IsFalse(map.IsBlocked(Cell.Of(spot + new Vec2(0f, side))));
            }
            if (x == 5.5f) Assert.AreEqual(0f, Vec2.Distance(spot, new Vec2(x, y)), Eps, "an open aim is kept");
        }

        [Test]
        public void TheShock_NeedsReachAndAClearLine()
        {
            Assert.AreEqual(0, Sim(Guard(3.9f, 1.5f, 0f)).ShockTarget(Economy.shock));
            Assert.AreEqual(-1, Sim(Guard(4.1f, 1.5f, 0f)).ShockTarget(Economy.shock), "too far");

            var walled = new StealthSim(new GeneratedLevel(1, GridMap.Parse(new[] { "######", "#PC.E#", "######" }), new[] { Guard(3.5f, 1.5f, 0f) }, null, 1), Config);
            Assert.AreEqual(-1, walled.ShockTarget(Economy.shock), "a crate is in the way");
        }

        [Test]
        public void TheShock_TakesTheNearest_AndSkipsAFrozenOne()
        {
            StealthSim sim = Sim(Guard(3.9f, 1.5f, 0f), Guard(1.5f, 3.5f, 90f));
            Assert.AreEqual(1, sim.Shock(Economy.shock));
            Assert.AreEqual(0, sim.Shock(Economy.shock));
            Assert.AreEqual(-1, sim.Shock(Economy.shock));
            Assert.AreEqual(0, Sim(Guard(1.5f, 3.5f, 90f), Guard(3.9f, 1.5f, 0f)).ShockTarget(Economy.shock), "whatever their order");
        }

        [Test]
        public void AFrozenGuard_LooksForThePlayerWhereHeStoodWhenHeFired()
        {
            StealthSim sim = Sim(Guard(3.5f, 1.5f, 0f));
            Vec2 stood = sim.PlayerPosition;
            sim.Shock(Economy.shock);
            float nearest = float.MaxValue;
            for (int i = 0; i < 1000 && sim.Outcome == Outcome.Playing && sim.Officers[0].State != OfficerState.Calm; i++)
            {
                // Out of his sight before the freeze ends.
                sim.Tick(new Vec2(i * Dt < 2.5f ? 1f : 0f, 0f), Dt);
                nearest = Math.Min(nearest, Vec2.Distance(sim.Officers[0].Pose.Position, stood));
            }
            Assert.Less(nearest, 0.6f);
        }

        [Test]
        public void ABottle_IsHeardOnlyAsFarAsTheEconomySays()
        {
            float far = 1.5f + Economy.bottle.hearCells;
            foreach (float step in new[] { -0.2f, 0.2f })
            {
                StealthSim sim = Sim(Guard(far + step, 1.5f, 0f));
                sim.ThrowBottle(Vec2.Zero, Economy.bottle);
                for (int i = 0; i < 200 && sim.Flights[0].Flying; i++) sim.Tick(Vec2.Zero, Dt);
                Assert.AreEqual(step < 0f ? OfficerState.Suspicious : OfficerState.Calm, sim.Officers[0].State);
            }
        }

        [Test]
        public void AFrozenGuard_IsHarmless_ThenSearchesWhereThePlayerStood()
        {
            StealthSim sim = Sim(Guard(3f, 1.5f, 180f));
            Officer guard = sim.Officers[0];
            for (int i = 0; i < 100 && !guard.Aiming; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.IsTrue(guard.Aiming, "even while he is aiming");

            Assert.AreEqual(0, sim.Shock(Economy.shock));
            Assert.AreEqual(OfficerState.Frozen, guard.State);
            Assert.IsFalse(guard.Aiming || guard.Fired);
            Assert.AreEqual(1f, guard.StopLeft, Eps);

            Pose stood = guard.Pose;
            Wait(sim, 2f);
            Assert.AreEqual(0.5f, guard.StopLeft, 0.01f);
            sim.MakeNoise(new Vec2(6.5f, 1.5f), 20f);
            guard.RaiseAlert(sim.PlayerPosition);
            for (int i = 0; i < 40; i++) sim.Tick(new Vec2(0.5f, 0f), Dt);
            Assert.Less(Vec2.Distance(sim.PlayerPosition, stood.Position), 0.6f, "the setup needs a touch");
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            Assert.AreEqual(OfficerState.Frozen, guard.State);
            Assert.AreEqual(0f, guard.Suspicion);
            Assert.AreEqual(stood.Position.X, guard.Pose.Position.X);
            Assert.AreEqual(stood.Facing, guard.Pose.Facing);

            for (int i = 0; i < 70; i++) sim.Tick(new Vec2(0f, 0.6f), Dt);
            Assert.AreEqual(OfficerState.Suspicious, guard.State, "about four seconds in all");
            Assert.AreEqual(0f, guard.StopLeft);
            Wait(sim, 0.1f);
            Assert.AreNotEqual(OfficerState.Calm, guard.State);
        }

        [Test]
        public void AFreeze_LastsAsLongAsTheEconomySays()
        {
            StealthSim sim = Sim(Guard(3.5f, 1.5f, 0f));
            sim.Shock(Economy.shock);
            int ticks = 0;
            while (sim.Officers[0].State == OfficerState.Frozen && ticks < 1000)
            {
                sim.Tick(Vec2.Zero, Dt);
                ticks++;
            }
            Assert.AreEqual(Economy.shock.seconds, ticks * Dt, 1.5f * Dt);
        }

        [Test]
        public void ARun_SpendsAnItemOnlyWhenItWorked()
        {
            Run run = Carrying("cash:0,bottle:2,shock:1,take:bottle.shock", out MemoryWardrobeStore store, Guard(12.5f, 4.5f, 0f));

            Assert.AreEqual(-1, run.Target(1));
            Assert.IsFalse(run.Tap(1, out _), "nobody in reach");
            Assert.IsFalse(run.Tap(0, out _), "a bottle is not tapped");
            Assert.IsFalse(run.Throw(1, Vec2.Zero));
            Assert.AreEqual(0, store.Saves);

            Assert.IsTrue(run.Throw(0, new Vec2(0f, 0.3f)));
            Assert.AreEqual(1, run.Kit.Left(0));
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("bottle:1", store.Text);
        }

        [Test]
        public void ARun_SpendsTheShockThatFrozeAGuard_InOneWrite()
        {
            Run run = Carrying("cash:0,shock:1,take:shock", out MemoryWardrobeStore store, Guard(3.5f, 1.5f, 0f));
            Assert.IsTrue(run.Tap(0, out int guard));
            Assert.AreEqual(0, guard);
            Assert.AreEqual(0, run.Kit.Left(0));
            Assert.AreEqual(1, store.Saves);
            StringAssert.DoesNotContain("shock", store.Text);
        }

        [Test]
        public void NobodyIsShocked_OnceTheLifeIsOver()
        {
            Run run = Carrying("cash:0,shock:1,take:shock", out MemoryWardrobeStore store, Guard(4f, 1.5f, 180f));
            for (int i = 0; i < 1000 && run.Sim.Outcome == Outcome.Playing; i++) run.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(Outcome.Shot, run.Sim.Outcome);
            Assert.LessOrEqual(Vec2.Distance(run.Sim.PlayerPosition, run.Sim.Officers[0].Pose.Position), Economy.shock.rangeCells, "the setup needs him in reach");
            Assert.IsFalse(run.Tap(0, out _));
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void AUsedItem_StaysGone_AfterALostLife_AndNothingIsThrownDuringTheStun()
        {
            Run run = Carrying("cash:0,bottle:2,take:bottle", out _, Guard(4.5f, 1.5f, 180f));
            Assert.IsTrue(run.Throw(0, new Vec2(0f, 0.3f)));
            StealthSim first = run.Sim;
            for (int i = 0; i < 1000 && run.Sim.Outcome == Outcome.Playing; i++) run.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(Outcome.Shot, run.Sim.Outcome);

            Assert.IsFalse(run.Throw(0, new Vec2(0f, 0.3f)), "stunned");
            for (int i = 0; i < 1000 && run.Sim == first; i++) run.Tick(Vec2.Zero, Dt);

            Assert.AreNotSame(first, run.Sim);
            Assert.AreEqual(1, run.Kit.Left(0));
            Assert.AreEqual(0, run.Sim.Flights.Count);
        }

        [Test]
        public void WithoutAKit_NothingCanBeUsed()
        {
            var run = new Run(Level(Guard(3f, 1.5f, 0f)), Config, 3);
            Assert.IsFalse(run.Throw(0, Vec2.Zero));
            Assert.IsFalse(run.Tap(0, out _));
            Assert.AreEqual(-1, run.Target(1));
        }

        [Test]
        public void SameActionsAtTheSameTicks_GiveTheSameRun()
        {
            string Play()
            {
                StealthSim sim = Sim(Guard(12.5f, 4.5f, 180f));
                var log = new System.Text.StringBuilder();
                for (int i = 0; i < 600; i++)
                {
                    if (i == 40) sim.ThrowBottle(new Vec2(0.6f, 0.2f), Economy.bottle);
                    if (i % 50 == 0) sim.Shock(Economy.shock);
                    sim.Tick(new Vec2(0.4f, 0f), Dt);
                    log.Append(sim.Officers[0].Pose.Position.X.ToString("R")).Append(sim.Officers[0].State).Append(sim.PlayerPosition.X.ToString("R"));
                }
                return log.ToString();
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void ATickWithItemsInPlay_DoesNotAllocate()
        {
            Run run = Carrying("cash:0,bottle:2,shock:1,take:bottle.shock", out _, Guard(3.9f, 1.5f, 0f), Guard(12.5f, 4.5f, 0f));
            run.Tap(1, out _);
            run.Throw(0, new Vec2(0.8f, 0f));
            run.Tick(Vec2.Zero, Dt);
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 200; i++)
                {
                    run.Tick(Vec2.Zero, Dt);
                    run.ThrowLanding(0, new Vec2(0.5f, 0.5f));
                    run.Target(1);
                }
            });
            Assert.AreEqual(0L, bytes);
        }
    }
}
