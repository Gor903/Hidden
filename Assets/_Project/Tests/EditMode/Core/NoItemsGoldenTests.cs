using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Exact bits of many runs played without items, so an item rule cannot leak into an ordinary run.
    public class NoItemsGoldenTests
    {
        const ulong Golden = 0xEFBD985C02ACF70CUL;
        const int Seeds = 150;
        const float Dt = 1f / 60f;
        const int MaxTicks = 2400;
        const int TicksPerPush = 30;
        const ulong FnvStart = 14695981039346656037UL;
        const ulong FnvPrime = 1099511628211UL;

        ulong hash;

        void Add(float value) => Add(BitConverter.ToInt32(BitConverter.GetBytes(value), 0));

        void Add(int value) => hash = (hash ^ (uint)value) * FnvPrime;

        [Test]
        public void WithoutItems_EveryTickIsAsBefore()
        {
#if UNITY_EDITOR
            Assert.Ignore("Unity's runtime rounds floats its own way; the plain .NET runner checks this.");
#endif
            var config = new StealthConfig();
            var generator = new LevelGenerator(LevelOne.Def(), config);
            hash = FnvStart;
            for (ulong seed = 1; seed <= Seeds; seed++)
            {
                Assert.IsTrue(generator.TryGenerate(seed, out GeneratedLevel level));
                Play(new Run(level, config, config.lives.count), new Rng(seed));
            }
            Assert.AreEqual(Golden, hash, "got 0x" + hash.ToString("X16"));
        }

        void Play(Run run, Rng rng)
        {
            Vec2 stick = Vec2.Zero;
            for (int tick = 0; tick < MaxTicks && !run.Over; tick++)
            {
                if (tick % TicksPerPush == 0) stick = Vec2.FromDegrees(rng.Range(0f, 360f)) * rng.Range(0f, 1f);
                run.Tick(stick, Dt);
                StealthSim sim = run.Sim;
                Add(sim.PlayerPosition.X);
                Add(sim.PlayerPosition.Y);
                Add((int)sim.Outcome);
                Add(run.Lives);
                foreach (Officer officer in sim.Officers)
                {
                    Add(officer.Pose.Position.X);
                    Add(officer.Pose.Position.Y);
                    Add(officer.Pose.Facing);
                    Add(officer.Suspicion);
                    Add((int)officer.State);
                }
                foreach (WallCamera camera in sim.Cameras) Add(camera.Suspicion);
            }
        }
    }
}
