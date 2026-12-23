using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class WallCameraTests
    {
        const float Dt = 0.02f;

        static readonly StealthConfig Config = new StealthConfig();
        static readonly ViewCone Cone = new ViewCone(Config.camera.coneDegrees / 2f, Config.camera.range);
        static readonly Vec2 InView = new Vec2(5.5f, 1.5f);
        static readonly Vec2 Away = new Vec2(1.5f, 3.5f);

        static readonly GridMap Room = GridMap.Parse(new[]
        {
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "##########",
        });

        static WallCamera Fixed(GridMap map = null) => new WallCamera(map ?? Room, new FixedPose(1.5f, 1.5f, 0f), Cone, Config);

        static void Run(WallCamera camera, Vec2 player, float seconds, float multiplier = 1f)
        {
            int ticks = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < ticks; i++) camera.Tick(player, multiplier, Dt);
        }

        [Test]
        public void SweepsOnItsSchedule_EvenWhileItSeesThePlayer()
        {
            var sweep = new CameraSweep(new Vec2(1.5f, 1.5f), 10f, 50f, 6f, 0.3f);
            var camera = new WallCamera(Room, sweep, Cone, Config);
            Assert.AreEqual(sweep.PoseAt(0f).Facing, camera.Pose.Facing);
            float time = 0f;
            for (int i = 0; i < 400; i++)
            {
                camera.Tick(InView, 1f, Dt);
                time += Dt;
                Assert.AreEqual(sweep.PoseAt(time).Facing, camera.Pose.Facing, 0.05f);
            }
        }

        [Test]
        public void FillsAndAlarms_AfterTheFillTime()
        {
            var camera = Fixed();
            Run(camera, InView, 0.4f);
            Assert.AreEqual(0.5f, camera.Suspicion, 0.01f);
            Assert.IsFalse(camera.Alarmed);
            Run(camera, InView, 0.44f);
            Assert.IsTrue(camera.Alarmed);
        }

        [Test]
        public void StopsAlarming_AndDrains_OnceThePlayerIsGone()
        {
            var camera = Fixed();
            Run(camera, InView, 1f);
            camera.Tick(Away, 1f, Dt);
            Assert.IsFalse(camera.Alarmed);
            Run(camera, Away, Config.suspicion.drainSeconds);
            Assert.AreEqual(0f, camera.Suspicion, 1e-3f);
        }

        [Test]
        public void HiddenPlayer_IsNotSeen()
        {
            var camera = Fixed();
            Run(camera, InView, 2f, 0f);
            Assert.AreEqual(0f, camera.Suspicion);
            Run(camera, InView, 2f, 0.5f);
            Assert.AreEqual(0f, camera.Suspicion);
        }

        [Test]
        public void CratesBlockIt()
        {
            var crate = GridMap.Parse(new[] { "########", "#..C...#", "########" });
            var camera = Fixed(crate);
            Run(camera, InView, 2f);
            Assert.AreEqual(0f, camera.Suspicion);
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            var camera = new WallCamera(Room, new CameraSweep(new Vec2(1.5f, 1.5f), 10f, 50f, 6f, 0.3f), Cone, Config);
            Assert.AreEqual(0L, Allocations.During(() => Run(camera, InView, 20f)));
            Assert.AreNotEqual(new CameraSweep(new Vec2(1.5f, 1.5f), 10f, 50f, 6f, 0.3f).PoseAt(0f).Facing, camera.Pose.Facing, "the camera never moved");
        }
    }
}
