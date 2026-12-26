using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LaterLevelsTests
    {
        const int Seeds = 400;
        const int ReplaySeeds = 100;
        const int TicksPerStep = 28;

        static readonly StealthConfig Config = new StealthConfig();

        static LevelDef Def(int number) => number == 1 ? LevelOne.Def() : number == 2 ? LaterLevels.Two() : number == 3 ? LaterLevels.Three() : LaterLevels.Four();

        static LevelGenerator Generator(int number) => new LevelGenerator(Def(number), Config, FourProof.Economy());

        static List<GeneratedLevel> Generate(int number, int count)
        {
            LevelGenerator generator = Generator(number);
            var levels = new List<GeneratedLevel>();
            for (ulong seed = 0; seed < (ulong)count; seed++)
            {
                Assert.IsTrue(generator.TryGenerate(seed, out GeneratedLevel level), "level " + number + ", seed " + seed + " gave no level");
                levels.Add(level);
            }
            return levels;
        }

        static float MedianRoute(int number)
        {
            List<GeneratedLevel> levels = Generate(number, Seeds);
            levels.Sort((a, b) => a.Solution.Seconds.CompareTo(b.Solution.Seconds));
            Console.WriteLine("level " + number + ": route median " + levels[Seeds / 2].Solution.Seconds.ToString("F1") + " p90 " + levels[Seeds * 9 / 10].Solution.Seconds.ToString("F1"));
            return levels[Seeds / 2].Solution.Seconds;
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void TheLevel_IsValid_AndItsFallbackSeedGenerates(int number)
        {
            CollectionAssert.IsEmpty(Def(number).Validate());
            Assert.IsTrue(Generator(number).TryGenerate(LaterLevels.FallbackSeed, out _));
        }

        // The measure of difficulty is the median length of the solver's unseen route.
        [Test]
        public void EverySeedIsSolvable_AndTheFirstThreeGetHarder()
        {
            float one = MedianRoute(1);
            float two = MedianRoute(2);
            float three = MedianRoute(3);
            Assert.Greater(two, one * 1.3f);
            Assert.Greater(three, two * 1.3f);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void TheRoute_IsUnseenInTheRealRules(int number)
        {
            foreach (GeneratedLevel level in Generate(number, ReplaySeeds))
            {
                Assert.IsNull(level.Plan, "it needs no items");
                var sim = new StealthSim(level, Config);
                IReadOnlyList<Cell> route = level.Solution.Route;
                float push = (Config.move.walkFrom + Config.move.runFrom) / 2f;
                for (int i = 1; i < route.Count; i++)
                {
                    Vec2 stick = (route[i].Center - route[i - 1].Center) * push;
                    for (int tick = 0; tick < TicksPerStep; tick++)
                    {
                        sim.Tick(stick, 1f / Config.move.walkSpeed / TicksPerStep);
                        Assert.IsFalse(sim.Noticed, "seed " + level.Seed + " at " + sim.Elapsed);
                    }
                }
                Assert.AreEqual(Outcome.Won, sim.Outcome, "seed " + level.Seed);
            }
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void TheEnvelopeAndAPrisonersThing_HavePlacesToLie(int number)
        {
            foreach (GeneratedLevel level in Generate(number, ReplaySeeds))
            {
                Assert.IsTrue(level.Envelope.HasValue && level.Thing.HasValue, "seed " + level.Seed);
                Assert.AreNotEqual(level.Envelope, level.Thing);
            }
        }

        // The first level has a way out without items, so asking for one there would be a lie.
        [Test]
        public void ALevelWithAWayOutWithoutItems_MayNotAskForThem()
        {
            LevelDef def = LevelOne.Def();
            def.needs = new[] { new NeedDef { id = "bottle", count = 1 } };
            def.lures = new[] { new CellDef { x = 1, y = 1 } };
            var generator = new LevelGenerator(def, Config, FourProof.Economy());
            for (ulong seed = 0; seed < 20; seed++) Assert.IsFalse(generator.TryGenerate(seed, out _), "seed " + seed);
        }

        // Cameras never stop him, so only being seen can fail this plan.
        [TestCase(180f, false)]
        [TestCase(90f, true)]
        public void APlanThatIsSeen_DoesNotCount(float cameraFacing, bool works)
        {
            GridMap map = GridMap.Parse(new[] { "########", "#P.....E", "########" });
            var camera = new EnemySpec(EnemyKind.Camera, new CameraSweep(new Vec2(5.9f, 1.5f), cameraFacing, 6f, 6f, 0f), Config.camera.View());
            var route = new List<Cell>();
            for (int x = 1; x <= 7; x++) route.Add(new Cell(x, 1));
            var plan = new ItemPlan(new SolveResult(route, 0f, 0), new PlanAction[0]);
            var level = new GeneratedLevel(0, map, new[] { camera }, plan.Walk, 1, plan: plan);
            var planner = new ItemPlanner(map, Config, FourProof.Economy(), new Cell[0]);
            Assert.AreEqual(works, planner.Works(level));
        }

        [Test]
        public void ALevelThatNeedsItems_WantsTheirNumbers()
        {
            Assert.Throws<ArgumentNullException>(() => new LevelGenerator(LaterLevels.Four(), Config));
        }
    }
}
