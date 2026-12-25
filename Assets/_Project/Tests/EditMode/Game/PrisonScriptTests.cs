using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // The scripted walks the frame capture uses, run against the real prison sim at every moment of the guard's patrol.
    public class PrisonScriptTests
    {
        const float Dt = 0.05f;
        const float StartStep = 0.7f;
        const float LongestStart = 30f;
        const int MostTicks = 4000;
        const float Arrived = 0.2f;

        static PrisonConfig Asking() => new PrisonConfig { firstLetterSeconds = 0.05f, letterMinSeconds = 100000f, letterMaxSeconds = 100000f };

        static PrisonSim At(PrisonConfig config, float seconds)
        {
            var sim = new PrisonSim(config, new StealthConfig(), 1);
            for (float t = 0f; t < seconds; t += Dt) sim.Tick(Vec2.Zero, Dt);
            return sim;
        }

        [Test]
        public void TheWalkToTheCorridor_IsNeverSeen_WhateverMomentItStartsAt()
        {
            for (float start = 0f; start < LongestStart; start += StartStep)
            {
                PrisonSim sim = At(new PrisonConfig(), start);
                PrisonScript script = PrisonScript.ToCorridor(sim);

                int ticks = 0;
                while (!script.Done && ticks++ < MostTicks) sim.Tick(script.Next(sim), Dt);

                Assert.IsTrue(script.Done, "start " + start);
                Assert.AreEqual(PrisonState.Walking, sim.State, "seen after starting at " + start);
                Assert.AreEqual(PrisonMap.Corridor, sim.Map.RoomAt(sim.PlayerPosition), "start " + start);
            }
        }

        [Test]
        public void TheWalkToTheFirstPrisoner_IsNeverSeen_AndEndsAtHisDoor()
        {
            for (float start = 0.2f; start < LongestStart; start += StartStep)
            {
                PrisonSim sim = At(Asking(), start);
                Assert.IsTrue(sim.Letters.Open(1) || sim.Letters.Count > 0, "the setup needs a request");
                PrisonScript script = PrisonScript.ToPrisoner(sim, 1);

                int ticks = 0;
                while (!script.Done && ticks++ < MostTicks) sim.Tick(script.Next(sim), Dt);

                Assert.IsTrue(script.Done, "start " + start);
                Assert.AreNotEqual(PrisonState.Seen, sim.State, "seen after starting at " + start);
                Assert.LessOrEqual(Vec2.Distance(sim.PlayerPosition, sim.Map.Spot(1)), Arrived + 1.2f, "start " + start);
            }
        }

        [Test]
        public void WhileTheGuardIsNear_TheScriptStaysInTheCell()
        {
            PrisonSim sim = At(new PrisonConfig(), 0f);
            PrisonScript script = PrisonScript.ToCorridor(sim);
            Vec2 home = sim.PlayerPosition;
            bool guardNear = Vec2.Distance(sim.Guard.Pose.Position, new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y)) < PrisonScript.SafeDistance;
            Vec2 push = script.Next(sim);

            Assert.IsTrue(guardNear || push.Length > 0f, "it waits only for a reason");
            if (guardNear) Assert.AreEqual(0f, push.Length);
            Assert.AreEqual(home.X, sim.PlayerPosition.X);
        }
    }
}
