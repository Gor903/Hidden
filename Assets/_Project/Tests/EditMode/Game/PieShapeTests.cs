using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class PieShapeTests
    {
        const float Eps = 1e-3f;

        static Vec2[] Outline(float share)
        {
            var outline = new Vec2[12];
            PieShape.Outline(new Vec2(2f, 3f), 1f, share, outline);
            return outline;
        }

        [Test]
        public void AQuarterLeft_IsTheTopRightQuarter()
        {
            Vec2[] outline = Outline(0.25f);
            Assert.AreEqual(2f, outline[0].X, Eps);
            Assert.AreEqual(3f, outline[1].X, Eps);
            Assert.AreEqual(3f, outline[1].Y, Eps);
            Assert.AreEqual(2f, outline[11].X, Eps);
            Assert.AreEqual(4f, outline[11].Y, Eps);
        }

        [TestCase(1f)]
        [TestCase(0.6f)]
        [TestCase(0.1f)]
        public void TheRim_RunsCounterClockwise(float share)
        {
            Vec2[] outline = Outline(share);
            for (int i = 1; i < outline.Length - 1; i++)
            {
                Vec2 a = outline[i] - outline[0];
                Vec2 b = outline[i + 1] - outline[0];
                Assert.Greater(a.X * b.Y - a.Y * b.X, 0f);
            }
        }
    }
}
