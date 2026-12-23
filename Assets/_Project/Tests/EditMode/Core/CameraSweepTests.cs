using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class CameraSweepTests
    {
        static CameraSweep Make(float phase = 0f) => new CameraSweep(new Vec2(3f, 4f), 90f, 50f, 8f, phase);

        [Test]
        public void StaysAtTheMount()
        {
            var s = Make();
            for (float t = 0f; t < 20f; t += 0.7f)
            {
                Assert.AreEqual(3f, s.PoseAt(t).Position.X);
                Assert.AreEqual(4f, s.PoseAt(t).Position.Y);
            }
        }

        [Test]
        public void SweepsAroundTheCentre()
        {
            var s = Make();
            Assert.AreEqual(90f, s.PoseAt(0f).Facing, 1e-3f);
            Assert.AreEqual(140f, s.PoseAt(2f).Facing, 1e-3f);
            Assert.AreEqual(90f, s.PoseAt(4f).Facing, 1e-3f);
            Assert.AreEqual(40f, s.PoseAt(6f).Facing, 1e-3f);
        }

        [Test]
        public void StaysWithinTheAmplitude()
        {
            var s = Make(0.31f);
            for (float t = -10f; t < 40f; t += 0.05f)
            {
                float f = s.PoseAt(t).Facing;
                Assert.GreaterOrEqual(f, 40f - 1e-3f);
                Assert.LessOrEqual(f, 140f + 1e-3f);
            }
        }

        [Test]
        public void IsPeriodic()
        {
            var s = Make(0.2f);
            for (float t = 0f; t < 8f; t += 0.3f)
                Assert.AreEqual(s.PoseAt(t).Facing, s.PoseAt(t + 8f).Facing, 1e-2f);
        }

        [Test]
        public void IsContinuousAcrossTheLoopSeam()
        {
            var s = Make();
            Assert.AreEqual(s.PoseAt(8f).Facing, s.PoseAt(8f - 1e-3f).Facing, 0.1f);
            Assert.AreEqual(s.PoseAt(0f).Facing, s.PoseAt(8f).Facing, 1e-2f);
        }

        [Test]
        public void Phase_StartsPartWayThroughTheSweep()
        {
            Assert.AreEqual(140f, Make(0.25f).PoseAt(0f).Facing, 1e-3f);
            Assert.AreEqual(Make().PoseAt(2f).Facing, Make(0.25f).PoseAt(0f).Facing, 1e-3f);
        }
    }
}
