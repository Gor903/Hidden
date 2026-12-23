using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class VisionTests
    {
        // 12x7 room with a wall column at x=7 covering y=1..3 (y=4 is a gap).
        static GridMap Room() => GridMap.Parse(new[]
        {
            "############",
            "#..........#",
            "#..........#",
            "#......#...#",
            "#......#...#",
            "#......#...#",
            "############",
        });

        static readonly ViewCone Cone = new ViewCone(25f, 5f);
        static readonly Pose Eye = new Pose(new Vec2(1.5f, 4.5f), 0f);

        static Vec2 At(float degrees, float distance) => Eye.Position + Vec2.FromDegrees(degrees) * distance;

        [Test]
        public void Sees_TargetStraightAhead()
        {
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, At(0f, 3f), 1f));
        }

        [Test]
        public void Sees_InsideTheAngleEdge()
        {
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, At(24f, 3f), 1f));
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, At(-24f, 3f), 1f));
        }

        [Test]
        public void Sees_NotOutsideTheAngleEdge()
        {
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, At(26f, 3f), 1f));
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, At(-26f, 3f), 1f));
        }

        [Test]
        public void Sees_NotBehind()
        {
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, At(180f, 1f), 1f));
        }

        [Test]
        public void Sees_FollowsTheFacing()
        {
            var up = new Pose(Eye.Position, 90f);
            Assert.IsTrue(Vision.Sees(Room(), up, Cone, At(90f, 1.5f), 1f));
            Assert.IsFalse(Vision.Sees(Room(), up, Cone, At(0f, 3f), 1f));
        }

        [Test]
        public void Sees_AngleWorksAcrossTheSeam()
        {
            var back = new Pose(new Vec2(6.5f, 4.5f), 180f);
            Assert.IsTrue(Vision.Sees(Room(), back, Cone, new Vec2(3.5f, 4.5f), 1f));
        }

        [Test]
        public void Sees_RangeEdge()
        {
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, At(0f, 4.9f), 1f));
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, At(0f, 5.1f), 1f));
        }

        [Test]
        public void Sees_ShadowShortensTheRange()
        {
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, At(0f, 3f), 1f));
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, At(0f, 3f), 0.5f));
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, At(0f, 2f), 0.5f));
        }

        [Test]
        public void Sees_MultiplierZero_NeverSees()
        {
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, At(0f, 0.5f), 0f));
            Assert.IsFalse(Vision.Sees(Room(), Eye, Cone, Eye.Position, 0f));
        }

        [Test]
        public void Sees_WallBlocks()
        {
            var eye = new Pose(new Vec2(5.5f, 2.5f), 0f);
            Assert.IsFalse(Vision.Sees(Room(), eye, Cone, new Vec2(8.5f, 2.5f), 1f));
        }

        [Test]
        public void Sees_GapInTheWallLetsLightThrough()
        {
            var eye = new Pose(new Vec2(5.5f, 4.5f), 0f);
            Assert.IsTrue(Vision.Sees(Room(), eye, Cone, new Vec2(8.5f, 4.5f), 1f));
        }

        [Test]
        public void Sees_TargetOnTheApex()
        {
            Assert.IsTrue(Vision.Sees(Room(), Eye, Cone, Eye.Position, 1f));
        }

        [Test]
        public void Outline_StartsAtTheApexAndStaysInRange()
        {
            var buffer = new Vec2[13];
            Vision.Outline(Room(), Eye, Cone, buffer);
            Assert.AreEqual(Eye.Position.X, buffer[0].X, 1e-4f);
            Assert.AreEqual(Eye.Position.Y, buffer[0].Y, 1e-4f);
            for (int i = 1; i < buffer.Length; i++)
                Assert.LessOrEqual(Vec2.Distance(Eye.Position, buffer[i]), Cone.Range + 1e-3f);
        }

        [Test]
        public void Outline_SpansTheConeEdgeToEdge()
        {
            var buffer = new Vec2[13];
            Vision.Outline(Room(), Eye, Cone, buffer);
            Assert.AreEqual(-25f, (buffer[1] - Eye.Position).AngleDegrees, 1e-2f);
            Assert.AreEqual(25f, (buffer[12] - Eye.Position).AngleDegrees, 1e-2f);
        }

        [Test]
        public void Outline_NeverPassesAWall()
        {
            var map = Room();
            var eye = new Pose(new Vec2(5.5f, 2.5f), 0f);
            var buffer = new Vec2[49];
            Vision.Outline(map, eye, new ViewCone(25f, 5f), buffer);
            for (int i = 1; i < buffer.Length; i++)
            {
                // 0.999 keeps float rounding at the wall face from deciding the result.
                Vec2 nearEnd = eye.Position + (buffer[i] - eye.Position) * 0.999f;
                Assert.IsTrue(GridRay.HasLine(map, eye.Position, nearEnd), "ray " + i);
                Assert.LessOrEqual(buffer[i].X, 7f + 1e-3f, "ray " + i + " crossed the wall column");
            }
        }

        [Test]
        public void Outline_ShortensAgainstAWall()
        {
            var eye = new Pose(new Vec2(5.5f, 2.5f), 0f);
            var buffer = new Vec2[5];
            Vision.Outline(Room(), eye, new ViewCone(10f, 5f), buffer);
            Assert.AreEqual(7f, buffer[3].X, 1e-3f);
        }
    }
}
