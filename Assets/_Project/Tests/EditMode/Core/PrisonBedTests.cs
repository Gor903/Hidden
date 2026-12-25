using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PrisonBedTests
    {
        const float Dt = 0.05f;

        static PrisonSim New() => new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), 3);

        static void Push(PrisonSim sim, float x, float y, float seconds)
        {
            for (float t = 0f; t < seconds && sim.State == PrisonState.Walking; t += Dt) sim.Tick(new Vec2(x, y), Dt);
        }

        [Test]
        public void TheBed_IsTheOuterWallOfHisOwnCell()
        {
            var map = new PrisonMap(new PrisonConfig());
            for (int up = 0; up < 3; up++) Assert.IsTrue(map.Floor.IsBlocked(Cell.Of(new Vec2(map.BedX, map.Home.Y + up))));
            Assert.IsFalse(map.Floor.IsBlocked(Cell.Of(new Vec2(map.BedX + 1f, map.Home.Y))));
        }

        [Test]
        public void StandingWhereHeStarts_OpensNothing()
        {
            PrisonSim sim = New();
            sim.GiftWaits = true;
            Push(sim, 0f, 0f, 5f);
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [TestCase(0f)]
        [TestCase(0.5f)]
        public void WalkingToTheBed_StopsHimThere_OnlyWhileAGiftWaits(float up)
        {
            PrisonSim sim = New();
            Push(sim, -0.5f, up, 3f);
            Assert.AreEqual(PrisonState.Walking, sim.State, "no gift, no stop");

            sim.GiftWaits = true;
            Push(sim, 0f, 0f, 1f);
            Assert.AreEqual(PrisonState.AtBed, sim.State, "a gift that comes while he stands there");

            Vec2 at = sim.PlayerPosition;
            sim.Tick(new Vec2(1f, 0f), Dt);
            Assert.AreEqual(at.X, sim.PlayerPosition.X, "nothing moves behind the screen");
        }

        // The cell under his has its bed in the same column.
        [Test]
        public void TheSameWallInAnotherCell_OpensNothing()
        {
            var config = new PrisonConfig { firstLetterSeconds = 100000f };
            var walker = new PrisonWalker(config, new StealthConfig());
            PrisonSim sim = New();
            sim.GiftWaits = true;
            int ticks = 0;
            Assert.IsTrue(PrisonWalker.WalkTo(sim, walker.Hide(0), ref ticks));
            int from = 0;
            foreach ((int room, int leaveAt) in walker.Plan(0, 2, ticks, out _))
            {
                for (; ticks < leaveAt; ticks++) sim.Tick(Vec2.Zero, Dt);
                foreach (Vec2 corner in walker.Way(from, room)) Assert.IsTrue(PrisonWalker.WalkTo(sim, corner, ref ticks));
                from = room;
            }

            // In from the doorway, up past the prisoner, then along to the bed.
            Push(sim, -0.5f, 0f, 1f);
            Push(sim, 0f, 0.5f, 1f);
            Push(sim, -0.5f, 0f, 3f);

            Assert.AreEqual(2, sim.Map.RoomAt(sim.PlayerPosition));
            Assert.LessOrEqual(sim.PlayerPosition.X - sim.Map.BedX, config.bedReach, "he stands at the bed");
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [Test]
        public void AfterClosing_HeMustStepAwayFirst()
        {
            PrisonSim sim = New();
            sim.GiftWaits = true;
            Push(sim, -0.5f, 0f, 3f);
            Assert.AreEqual(PrisonState.AtBed, sim.State);
            sim.LeaveBed();
            Push(sim, -0.5f, 0f, 2f);
            Assert.AreEqual(PrisonState.Walking, sim.State);

            Push(sim, 0.5f, 0f, 1f);
            Push(sim, -0.5f, 0f, 3f);
            Assert.AreEqual(PrisonState.AtBed, sim.State);

            sim.ReturnHome();
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }
    }
}
