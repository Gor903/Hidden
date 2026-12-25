using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PrisonSimTests
    {
        const float Dt = 0.05f;

        static PrisonConfig Fast() => new PrisonConfig { firstLetterSeconds = 0.05f, letterMinSeconds = 0.05f, letterMaxSeconds = 0.05f };

        static PrisonConfig Silent() => new PrisonConfig { firstLetterSeconds = 100000f };

        static PrisonSim New(PrisonConfig config) => new PrisonSim(config, new StealthConfig(), 3);

        static void Rest(PrisonSim sim, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) sim.Tick(Vec2.Zero, Dt);
        }

        // Stands in the corridor before the player's own cell until the guard comes by.
        static void BeSeen(PrisonSim sim)
        {
            int ticks = 0;
            PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y), ref ticks);
            for (int i = 0; i < 2000 && sim.State == PrisonState.Walking; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(PrisonState.Seen, sim.State);
        }

        [Test]
        public void InADoorway_TheGuardWalksPast_AndNeverMinds()
        {
            PrisonSim sim = New(Silent());
            int ticks = 0;
            PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX - 0.95f, sim.Map.Door(0).Y), ref ticks);
            for (int i = 0; i < 1200; i++)
            {
                sim.Tick(Vec2.Zero, Dt);
                Assert.AreEqual(OfficerState.Calm, sim.Guard.State);
                Assert.AreEqual(0f, sim.Guard.Suspicion);
            }
            Assert.IsTrue(sim.PlayerSafe);
        }

        [Test]
        public void SeenInTheCorridor_TheNearestRequestIsGone_AndHeIsHome()
        {
            PrisonSim sim = New(Fast());
            Rest(sim, 1f);
            Assert.AreEqual(5, sim.Letters.Count);
            int nearest = 1;
            while (!sim.Letters.Open(nearest)) nearest++;

            BeSeen(sim);

            Assert.AreEqual(nearest, sim.LostRoom);
            Assert.IsFalse(sim.Letters.Open(nearest));
            Assert.AreEqual(4, sim.Letters.Count);
            Assert.AreEqual(sim.Map.Home.X, sim.PlayerPosition.X);
            Assert.AreEqual(OfficerState.Calm, sim.Guard.State);
        }

        [Test]
        public void SeenWithNobodyAsking_LosesNothing()
        {
            PrisonSim sim = New(Silent());
            BeSeen(sim);
            Assert.AreEqual(-1, sim.LostRoom);
        }

        [Test]
        public void WhileThePopupIsUp_NothingMoves_AndAfterItTheGuardWalksAway()
        {
            PrisonSim sim = New(Silent());
            BeSeen(sim);
            Vec2 guard = sim.Guard.Pose.Position;
            sim.Tick(new Vec2(1f, 0f), Dt);
            Assert.AreEqual(guard.Y, sim.Guard.Pose.Position.Y);
            Assert.AreEqual(sim.Map.Home.X, sim.PlayerPosition.X);

            sim.Continue();
            sim.Tick(new Vec2(0.5f, 0f), Dt);
            Assert.Less(sim.Guard.Pose.Position.Y, guard.Y);
            Assert.Greater(sim.PlayerPosition.X, sim.Map.Home.X);
        }

        [Test]
        public void ATouchFromBehind_CountsAsSeen()
        {
            PrisonSim sim = New(Silent());
            int ticks = 0;
            PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y), ref ticks);
            for (int i = 0; i < 400 && sim.State == PrisonState.Walking; i++) sim.Tick(new Vec2(0f, -1f), Dt);
            Assert.AreEqual(PrisonState.Seen, sim.State);
        }

        [Test]
        public void ReachingAnAskingPrisoner_StartsHisJob_AndFinishingUsesTheRequestUp()
        {
            PrisonSim sim = Asking(out int room);

            Assert.AreEqual(PrisonState.AtPrisoner, sim.State);
            Assert.AreEqual(room, sim.JobRoom);
            sim.EndJob(finished: true);
            Assert.IsFalse(sim.Letters.Open(room));
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [Test]
        public void AJobGivenUp_KeepsTheRequest_ButHeMustStepAwayFirst()
        {
            PrisonSim sim = Asking(out int room);
            sim.EndJob(finished: false);
            Assert.IsTrue(sim.Letters.Open(room));

            Rest(sim, 1f);
            Assert.AreEqual(PrisonState.Walking, sim.State, "standing still must not start it again");

            int ticks = 0;
            PrisonWalker.WalkTo(sim, sim.Map.Door(room), ref ticks);
            Vec2 inside = sim.Map.Spot(room);
            Assert.IsFalse(PrisonWalker.WalkTo(sim, inside, ref ticks));
            Assert.AreEqual(room, sim.JobRoom);
        }

        // The player at the prisoner across the corridor, who asked as the first one.
        static PrisonSim Asking(out int room)
        {
            for (ulong seed = 1; seed < 200; seed++)
            {
                var sim = new PrisonSim(new PrisonConfig { firstLetterSeconds = 0.05f, letterMinSeconds = 100000f, letterMaxSeconds = 100000f }, new StealthConfig(), seed);
                Rest(sim, 0.2f);
                room = 1;
                if (!sim.Letters.Open(room)) continue;
                int ticks = 0;
                PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks);
                PrisonWalker.WalkTo(sim, sim.Map.Spot(1), ref ticks);
                return sim;
            }
            Assert.Fail("no seed asks across the corridor first");
            room = 0;
            return null;
        }

        [Test]
        public void ComingBackFromALevel_KeepsTheRequests()
        {
            PrisonSim sim = New(Fast());
            Rest(sim, 1f);
            int ticks = 0;
            PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks);
            sim.ReturnHome();
            Assert.AreEqual(5, sim.Letters.Count);
            Assert.AreEqual(sim.Map.Home.X, sim.PlayerPosition.X);
        }

        [Test]
        public void ATick_AllocatesNothing()
        {
            PrisonConfig config = Fast();
            PrisonSim sim = New(config);
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 400; i++) sim.Tick(new Vec2(i % 20 < 10 ? 0.5f : -0.5f, 0f), Dt);
            });
            Assert.AreEqual(0L, bytes);
            Assert.AreEqual(config.lettersAtOnce, sim.Letters.Count, "the run raised no requests");
        }
    }
}
