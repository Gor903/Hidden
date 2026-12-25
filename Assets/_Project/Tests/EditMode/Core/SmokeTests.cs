using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // One circle for the rule and the picture: what it hides and how far a ray gets.
    public class SmokeTests
    {
        const float Eps = 1e-3f;
        static readonly string[] Room = { "##########", "#........#", "#........#", "#P.......#", "##########" };
        static readonly GridMap Map = GridMap.Parse(Room);
        static readonly Vec2 West = new Vec2(1.5f, 2.5f);
        static readonly Vec2 East = new Vec2(8.5f, 2.5f);

        static Smoke Cloud(float x, float y, float radius = 1f)
        {
            var smoke = new Smoke();
            smoke.Add(new Vec2(x, y), radius, 1f);
            return smoke;
        }

        [Test]
        public void ItHidesWhatIsBehindItInItAndFromInsideIt()
        {
            Smoke smoke = Cloud(5f, 2.5f);
            Assert.IsTrue(smoke.Hides(West, East), "through it");
            Assert.IsTrue(smoke.Hides(East, West), "and back");
            Assert.IsTrue(smoke.Hides(West, new Vec2(4.5f, 2.5f)), "into it");
            Assert.IsTrue(smoke.Hides(new Vec2(4.5f, 2.5f), West), "out of it");
            Assert.IsTrue(smoke.Hides(new Vec2(4.8f, 2.5f), new Vec2(5.2f, 2.5f)), "both inside");
            Assert.IsTrue(smoke.Hides(new Vec2(5f, 2.5f), new Vec2(5f, 2.5f)), "on one spot inside");
        }

        [Test]
        public void ItHidesNothingElse()
        {
            Smoke smoke = Cloud(5f, 2.5f);
            Assert.IsFalse(smoke.Hides(West, new Vec2(3.9f, 2.5f)), "in front of it");
            Assert.IsFalse(smoke.Hides(new Vec2(6.1f, 2.5f), East), "behind the viewer");
            Assert.IsFalse(smoke.Hides(new Vec2(1.5f, 3.6f), new Vec2(8.5f, 3.6f)), "past its side");
            Assert.IsFalse(smoke.Hides(West, West));
            Assert.IsFalse(new Smoke().Hides(West, East), "clear air");
        }

        [Test]
        public void ARay_StopsAtTheNearestEdge()
        {
            Smoke smoke = Cloud(6f, 2.5f);
            smoke.Add(new Vec2(4f, 2.5f), 0.5f, 1f);
            var right = new Vec2(1f, 0f);
            Assert.AreEqual(2f, smoke.Cast(West, right, 9f), Eps);
            Assert.AreEqual(1f, smoke.Cast(West, right, 1f), Eps, "never past the end asked for");
            Assert.AreEqual(9f, smoke.Cast(West, new Vec2(-1f, 0f), 9f), Eps);
            Assert.AreEqual(0f, smoke.Cast(new Vec2(4.2f, 2.5f), right, 9f), Eps);
        }

        [Test]
        public void ItClearsOnTime_AndItsPlaceIsReused()
        {
            Smoke smoke = Cloud(5f, 2.5f);
            smoke.Tick(0.6f);
            Assert.AreEqual(0.4f, smoke.Clouds[0].Left, Eps);
            Assert.IsTrue(smoke.Hides(West, East));
            smoke.Tick(0.5f);
            Assert.IsFalse(smoke.Hides(West, East));
            Assert.AreEqual(0f, smoke.Clouds[0].Left);
            smoke.Add(new Vec2(3f, 2.5f), 1f, 1f);
            Assert.AreEqual(1, smoke.Clouds.Count);
            Assert.AreEqual(1f, smoke.Clouds[0].Left);
        }

        [Test]
        public void BothZones_AreBlind()
        {
            var field = new ViewField(new ViewCone(30f, 6f), new ViewCone(100f, 6f), 0.5f);
            var eye = new Pose(West, 0f);
            var side = new Pose(West, 60f);
            var target = new Vec2(6.5f, 2.5f);
            Assert.AreEqual(1f, Vision.Exposure(Map, eye, field, target, 1f));
            Assert.AreEqual(0.5f, Vision.Exposure(Map, side, field, target, 1f));
            Smoke smoke = Cloud(4f, 2.5f);
            Assert.AreEqual(0f, Vision.Exposure(Map, eye, field, target, 1f, smoke));
            Assert.AreEqual(0f, Vision.Exposure(Map, side, field, target, 1f, smoke));
        }

        [Test]
        public void TheDrawnCone_EndsWhereTheRuleEnds()
        {
            Smoke smoke = Cloud(4.5f, 2.8f, 0.7f);
            var cone = new ViewCone(40f, 6f);
            var eye = new Pose(West, 0f);
            var outline = new Vec2[60];
            Vision.Outline(Map, eye, cone, outline, smoke);
            int cut = 0;
            for (int i = 1; i < outline.Length; i++)
            {
                Vec2 ray = outline[i] - eye.Position;
                Vec2 dir = ray * (1f / ray.Length);
                Assert.IsFalse(smoke.Hides(eye.Position, eye.Position + dir * (ray.Length - 0.01f)), "short of the edge, ray " + i);
                if (Math.Abs(Vec2.Distance(outline[i], new Vec2(4.5f, 2.8f)) - 0.7f) > 0.01f) continue;
                cut++;
                Assert.IsTrue(smoke.Hides(eye.Position, eye.Position + dir * (ray.Length + 0.05f)) || Math.Abs(Vec2.Dot(dir, outline[i] - new Vec2(4.5f, 2.8f))) < 0.1f,
                    "past the edge, ray " + i);
            }
            Assert.Greater(cut, 10, "the cloud cuts the cone");
            Vision.Outline(Map, new Pose(new Vec2(4.5f, 2.8f), 0f), cone, outline, smoke);
            foreach (Vec2 point in outline) Assert.AreEqual(4.5f, point.X, Eps, "from inside there is no cone");
        }
    }
}
