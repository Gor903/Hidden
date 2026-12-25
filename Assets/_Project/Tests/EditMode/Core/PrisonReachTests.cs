using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The walk has to be possible without luck: every prisoner, from any moment of the patrol, there and back.
    public class PrisonReachTests
    {
        const float Dt = 0.05f;
        const int StartsPerTrip = 12;
        const float LongestRoundTrip = 45f;

        static PrisonConfig Quiet() => new PrisonConfig { firstLetterSeconds = 100000f };

        [Test]
        public void EveryCell_CanBeReachedAndLeftUnseen_FromAnyMomentOfThePatrol()
        {
            var config = Quiet();
            var stealth = new StealthConfig();
            var walker = new PrisonWalker(config, stealth);
            var map = new PrisonMap(config);
            float period = 2f * (Vec2.Distance(map.PatrolTop, map.PatrolBottom) / config.patrolSpeed + config.patrolWaitSeconds + 180f / stealth.officer.turnSpeed);
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                float worst = 0f;
                for (int i = 0; i < StartsPerTrip; i++)
                {
                    var sim = new PrisonSim(config, stealth, 1);
                    int ticks = 0;
                    Assert.IsTrue(PrisonWalker.WalkTo(sim, walker.Hide(0), ref ticks));
                    int begin = Math.Max(ticks, (int)(period * i / StartsPerTrip / Dt));
                    float first = Follow(walker, sim, 0, room, begin, ref ticks);
                    float back = Follow(walker, sim, room, 0, ticks, ref ticks);
                    worst = Math.Max(worst, first + back);
                    Assert.AreEqual(OfficerState.Calm, sim.Guard.State);
                }
                Assert.Less(worst, LongestRoundTrip, "room " + room);
            }
        }

        static float Follow(PrisonWalker walker, PrisonSim sim, int from, int to, int start, ref int ticks)
        {
            List<(int Room, int LeaveAt)> plan = walker.Plan(from, to, start, out int end);
            Assert.IsNotNull(plan, "no unseen way from " + from + " to " + to + " at " + start);
            int at = from;
            foreach ((int room, int leaveAt) in plan)
            {
                for (; ticks < leaveAt; ticks++) sim.Tick(Vec2.Zero, Dt);
                foreach (Vec2 corner in walker.Way(at, room))
                    Assert.IsTrue(PrisonWalker.WalkTo(sim, corner, ref ticks), "seen between " + at + " and " + room);
                at = room;
            }
            return (ticks - start) * Dt;
        }

        // Without the guard mattering there would be no game.
        [Test]
        public void RunningBlindly_IsOftenSeen()
        {
            var walker = new PrisonWalker(Quiet(), new StealthConfig());
            int seen = 0;
            for (int i = 0; i < StartsPerTrip; i++)
            {
                var sim = new PrisonSim(Quiet(), new StealthConfig(), 1);
                int ticks = 0;
                PrisonWalker.WalkTo(sim, walker.Hide(0), ref ticks);
                for (int wait = 0; wait < i * 48; wait++) sim.Tick(Vec2.Zero, Dt);
                foreach (Vec2 corner in walker.Way(0, 9)) PrisonWalker.WalkTo(sim, corner, ref ticks);
                foreach (Vec2 corner in walker.Way(9, 0)) PrisonWalker.WalkTo(sim, corner, ref ticks);
                if (sim.State == PrisonState.Seen) seen++;
            }
            Assert.GreaterOrEqual(seen, StartsPerTrip / 2);
        }
    }
}
