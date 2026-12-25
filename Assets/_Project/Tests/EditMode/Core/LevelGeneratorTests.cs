using System;
using System.Collections.Generic;
using System.Diagnostics;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LevelGeneratorTests
    {
        const int ManySeeds = 5000;
        const int ReplaySeeds = 500;
        // Splits a walking step so replay ticks land exactly on cell centres.
        const int TicksPerStep = 28;

        static readonly StealthConfig Config = new StealthConfig();

        static LevelGenerator Generator() => new LevelGenerator(LevelOne.Def(), Config);

        static GeneratedLevel Generate(LevelGenerator generator, ulong seed)
        {
            Assert.IsTrue(generator.TryGenerate(seed, out GeneratedLevel level), "seed " + seed + " gave no level");
            return level;
        }

        static void AssertSame(GeneratedLevel a, GeneratedLevel b)
        {
            Assert.AreEqual(a.Seed, b.Seed);
            Assert.AreEqual(a.Attempts, b.Attempts);
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
            for (int e = 0; e < a.Enemies.Count; e++)
            {
                Assert.AreEqual(a.Enemies[e].Kind, b.Enemies[e].Kind);
                for (float t = 0f; t < 60f; t += 0.73f)
                {
                    Pose p = a.Enemies[e].Motion.PoseAt(t);
                    Pose q = b.Enemies[e].Motion.PoseAt(t);
                    Assert.AreEqual(p.Position.X, q.Position.X);
                    Assert.AreEqual(p.Position.Y, q.Position.Y);
                    Assert.AreEqual(p.Facing, q.Facing);
                }
            }
            CollectionAssert.AreEqual(a.Solution.Route, b.Solution.Route);
            Assert.AreEqual(a.Envelope, b.Envelope);
        }

        static bool HasReachableEnvelope(GeneratedLevel level, List<Cell> path)
        {
            if (!level.Envelope.HasValue) return false;
            Cell at = level.Envelope.Value;
            TileKind kind = level.Map.At(at);
            return (kind == TileKind.Floor || kind == TileKind.Shadow) && GridPath.Find(level.Map, level.Map.Start, at, path) && !path.Exists(level.Map.IsExit);
        }

        [Test]
        public void SameSeed_SameLevel()
        {
            LevelGenerator reused = Generator();
            for (ulong seed = 0; seed < 40; seed++)
                AssertSame(Generate(Generator(), seed), Generate(reused, seed));
        }

        [Test]
        public void DifferentSeeds_Differ()
        {
            LevelGenerator generator = Generator();
            var seen = new HashSet<string>();
            for (ulong seed = 0; seed < 50; seed++)
            {
                GeneratedLevel level = Generate(generator, seed);
                Pose officer = level.Enemies[0].Motion.PoseAt(0f);
                Pose camera = level.Enemies[1].Motion.PoseAt(0f);
                seen.Add(officer.Position + " " + officer.Facing + " " + camera.Position + " " + camera.Facing);
            }
            Assert.AreEqual(50, seen.Count);
        }

        [Test]
        public void EverySlot_IsFilledInOrder_WithTheConfiguredCones()
        {
            GeneratedLevel level = Generate(Generator(), 3);
            Assert.AreEqual(3UL, level.Seed);
            Assert.AreEqual(2, level.Enemies.Count);
            Assert.AreEqual(EnemyKind.Patrol, level.Enemies[0].Kind);
            Assert.AreEqual(Config.officer.focusDegrees / 2f, level.Enemies[0].View.Focus.HalfAngle);
            Assert.AreEqual(Config.officer.range, level.Enemies[0].View.Focus.Range);
            Assert.AreEqual(EnemyKind.Camera, level.Enemies[1].Kind);
            Assert.AreEqual(Config.camera.coneDegrees / 2f, level.Enemies[1].View.Focus.HalfAngle);
            Assert.AreEqual(Config.camera.range, level.Enemies[1].View.Focus.Range);
        }

        [Test]
        public void NoEnemy_SeesHalfwayAcrossTheRoom()
        {
            GeneratedLevel level = Generate(Generator(), 3);
            float halfRoom = (level.Map.Width - 2) / 2f;
            foreach (EnemySpec enemy in level.Enemies) Assert.Less(enemy.View.Focus.Range, halfRoom, enemy.Kind.ToString());
        }

        [Test]
        public void EveryChoice_IsUsed()
        {
            LevelGenerator generator = Generator();
            var mounts = new HashSet<float>();
            var longRoute = new HashSet<bool>();
            var clockwise = new HashSet<bool>();
            for (ulong seed = 0; seed < 200; seed++)
            {
                GeneratedLevel level = Generate(generator, seed);
                mounts.Add(level.Enemies[1].Motion.PoseAt(0f).Position.Y);
                float right = 0f;
                bool upOnTheLeft = false;
                for (float t = 0f; t < 40f; t += 0.1f)
                {
                    Pose pose = level.Enemies[0].Motion.PoseAt(t);
                    right = Math.Max(right, pose.Position.X);
                    if (pose.Position.X < 2.6f && pose.Position.Y > 9f && pose.Position.Y < 11f) upOnTheLeft = pose.Facing > 0f;
                }
                longRoute.Add(right > 8f);
                clockwise.Add(upOnTheLeft);
            }
            Assert.AreEqual(4, mounts.Count, "camera mounts");
            Assert.AreEqual(2, longRoute.Count, "routes");
            Assert.AreEqual(2, clockwise.Count, "directions");
        }

        [Test]
        public void Timings_StayInTheirRanges()
        {
            LevelGenerator generator = Generator();
            GenerationConfig g = Config.generation;
            for (ulong seed = 0; seed < 100; seed++)
            {
                GeneratedLevel level = Generate(generator, seed);
                float period = ((PatrolSchedule)level.Enemies[0].Motion).Period;
                float right = 0f;
                for (float t = 0f; t < period; t += 0.05f) right = Math.Max(right, level.Enemies[0].Motion.PoseAt(t).Position.X);
                float length = right > 8f ? 24f : 20f;
                float turning = 360f / Config.officer.turnSpeed;
                Assert.GreaterOrEqual(period, length / (Config.officer.patrolSpeed * (1f + g.speedJitter)) + 4f * g.cornerWaitMin + turning - 1e-3f);
                Assert.LessOrEqual(period, length / (Config.officer.patrolSpeed * (1f - g.speedJitter)) + 4f * g.cornerWaitMax + turning + 1e-3f);
            }
        }

        [Test]
        public void SpacingRules_Hold()
        {
            LevelGenerator generator = Generator();
            GenerationConfig g = Config.generation;
            for (ulong seed = 0; seed < 300; seed++)
            {
                GeneratedLevel level = Generate(generator, seed);
                for (int i = 0; i < level.Enemies.Count; i++)
                {
                    Vec2 at = level.Enemies[i].Motion.PoseAt(0f).Position;
                    if (level.Enemies[i].Kind == EnemyKind.Patrol)
                        Assert.GreaterOrEqual(Vec2.Distance(at, level.Map.Start.Center), g.startDistance);
                    for (int j = 0; j < i; j++)
                        Assert.GreaterOrEqual(Vec2.Distance(at, level.Enemies[j].Motion.PoseAt(0f).Position), g.enemySpacing);
                }
            }
        }

        [Test]
        public void TheStart_IsUnseenForTheFirstSeconds()
        {
            // No mount on the first level can see its start, so this one has a camera whose swing ends on it.
            var watched = new LevelDef
            {
                id = "watched",
                map = new[] { "##########", "#E.......#", "#........#", "#........#", "#P.......#", "##########" },
                slots = new[]
                {
                    new EnemySlotDef { name = "eye", allowed = new[] { "Camera" }, mounts = new[] { new MountDef { x = 5.5f, y = 1.5f, facing = 130f } } },
                },
            };
            var generator = new LevelGenerator(watched, Config);
            int rerolled = 0;
            for (ulong seed = 0; seed < 100; seed++)
            {
                GeneratedLevel level = Generate(generator, seed);
                if (level.Attempts > 1) rerolled++;
                foreach (EnemySpec enemy in level.Enemies)
                    for (float t = 0f; t <= Config.generation.unseenStartSeconds; t += 0.02f)
                        Assert.AreEqual(0f, Vision.Exposure(level.Map, enemy.Motion.PoseAt(t), enemy.View, level.Map.Start.Center, 1f), "seed " + seed + " at " + t);
            }
            Assert.Greater(rerolled, 0, "the rule was never needed, so this proves nothing");
        }

        [Test]
        public void FallbackSeed_Generates()
        {
            Assert.IsTrue(Generate(Generator(), LevelOne.FallbackSeed).Solution.Solvable);
        }

        [Test]
        public void AnImpossibleLevel_FailsAfterTheLastAttempt()
        {
            LevelDef sealedExit = LevelOne.Def();
            sealedExit.map[1] = "############";
            sealedExit.slots = null;
            Assert.IsFalse(new LevelGenerator(sealedExit, Config).TryGenerate(1, out GeneratedLevel level));
            Assert.IsNull(level);
        }

        [Test]
        public void ALevelWithoutEnemies_Generates()
        {
            LevelDef empty = LevelOne.Def();
            empty.slots = null;
            GeneratedLevel level = Generate(new LevelGenerator(empty, Config), 1);
            Assert.AreEqual(0, level.Enemies.Count);
            Assert.AreEqual(1, level.Attempts);
        }

        [Test]
        public void ABrokenLevel_IsRefusedWithTheReason()
        {
            LevelDef broken = LevelOne.Def();
            broken.map[13] = "#.....#.ss.#";
            var error = Assert.Throws<ArgumentException>(() => new LevelGenerator(broken, Config));
            StringAssert.Contains("start", error.Message);
        }

        [Test]
        public void FiveThousandSeeds_AllSolvable()
        {
            LevelGenerator generator = Generator();
            var routes = new List<float>();
            long attempts = 0;
            int mostAttempts = 0;
            long tests = 0;
            int mostTests = 0;
            var failed = new List<ulong>();
            var noEnvelope = new List<ulong>();
            var path = new List<Cell>();
            Stopwatch clock = Stopwatch.StartNew();
            for (ulong seed = 0; seed < ManySeeds; seed++)
            {
                if (!generator.TryGenerate(seed, out GeneratedLevel level))
                {
                    failed.Add(seed);
                    continue;
                }
                if (!HasReachableEnvelope(level, path)) noEnvelope.Add(seed);
                routes.Add(level.Solution.Seconds);
                attempts += level.Attempts;
                mostAttempts = Math.Max(mostAttempts, level.Attempts);
                tests += level.Solution.VisibilityTests;
                mostTests = Math.Max(mostTests, level.Solution.VisibilityTests);
            }
            clock.Stop();
            Assert.AreEqual(0, failed.Count, "unsolved seeds: " + string.Join(", ", failed));
            Assert.AreEqual(0, noEnvelope.Count, "seeds without a reachable envelope: " + string.Join(", ", noEnvelope));
            routes.Sort();
            Console.WriteLine(ManySeeds + " seeds in " + clock.Elapsed.TotalSeconds.ToString("F1") + " s"
                + "; attempts mean " + ((double)attempts / ManySeeds).ToString("F2") + " max " + mostAttempts
                + "; route s fastest " + routes[0].ToString("F1") + " median " + routes[ManySeeds / 2].ToString("F1") + " p95 " + routes[ManySeeds * 95 / 100].ToString("F1") + " slowest " + routes[ManySeeds - 1].ToString("F1")
                + "; visibility tests mean " + tests / ManySeeds + " max " + mostTests);
        }

        [Test]
        public void Replay_FiveHundredSeeds_WinsWithSuspicionBelowOneTenth()
        {
            LevelGenerator generator = Generator();
            float worst = 0f;
            for (ulong seed = 0; seed < ReplaySeeds; seed++)
                worst = Math.Max(worst, Replay(Generate(generator, seed)));
            Console.WriteLine("Highest suspicion over " + ReplaySeeds + " replays: " + worst.ToString("F3"));
        }

        // On this seed an officer's sight line grazes a wall corner, where rounding once let the game see more than the solver.
        [TestCase(16555UL)]
        public void Replay_WithASightLineGrazingACorner_StaysUnseen(ulong seed)
        {
            Replay(Generate(Generator(), seed));
        }

        // Walks the solver's route through the real rules and returns the highest suspicion any enemy reached.
        static float Replay(GeneratedLevel level)
        {
            var sim = new StealthSim(level, Config);
            IReadOnlyList<Cell> route = level.Solution.Route;
            float push = (Config.move.walkFrom + Config.move.runFrom) / 2f;
            float dt = 1f / Config.move.walkSpeed / TicksPerStep;
            float worst = 0f;
            for (int i = 1; i < route.Count; i++)
            {
                Vec2 stick = (route[i].Center - route[i - 1].Center) * push;
                for (int tick = 0; tick < TicksPerStep; tick++)
                {
                    sim.Tick(stick, dt);
                    foreach (Officer officer in sim.Officers)
                    {
                        Assert.AreEqual(OfficerState.Calm, officer.State, "seed " + level.Seed + " at " + sim.Elapsed);
                        worst = Math.Max(worst, officer.Suspicion);
                    }
                    foreach (WallCamera camera in sim.Cameras) worst = Math.Max(worst, camera.Suspicion);
                }
                if (sim.Outcome != Outcome.Won) Assert.LessOrEqual(Vec2.Distance(route[i].Center, sim.PlayerPosition), 0.01f, "off the route, seed " + level.Seed);
            }
            Assert.AreEqual(Outcome.Won, sim.Outcome, "seed " + level.Seed);
            Assert.Less(worst, 0.1f, "seed " + level.Seed);
            return worst;
        }
    }
}
