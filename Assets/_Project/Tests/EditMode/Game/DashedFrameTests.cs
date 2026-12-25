using System;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class DashedFrameTests
    {
        const float Eps = 0.01f;

        // The laundry's frame in the concept: 328x338 outside, a 20 px corner on the stroke's middle, an 8 px line of 22 on and 16 off.
        static DashedFrame Concept() => new DashedFrame(328f, 338f, 20f, 8f, 22f, 16f);

        [Test]
        public void ADashStartsEveryPeriod_AndTheLastOneMayBeShort()
        {
            float perimeter = 2f * (320f - 40f) + 2f * (330f - 40f) + 2f * (float)Math.PI * 20f;
            Assert.AreEqual((int)Math.Ceiling(perimeter / 38f), Concept().Dashes);
            Assert.AreEqual(33f + 1f, Concept().Dashes, "33 whole periods and a piece of the 34th");
        }

        [Test]
        public void TheLine_StaysBetweenTheOuterEdgeAndTheStrokeWidth()
        {
            DashedFrame frame = Concept();
            float reachX = 0f;
            float reachY = 0f;
            foreach (Vec2 p in frame.Points)
            {
                reachX = Math.Max(reachX, Math.Abs(p.X));
                reachY = Math.Max(reachY, Math.Abs(p.Y));
                Assert.LessOrEqual(Math.Abs(p.X), 164f + Eps);
                Assert.LessOrEqual(Math.Abs(p.Y), 169f + Eps);
                Assert.IsTrue(Math.Abs(p.X) >= 156f - Eps || Math.Abs(p.Y) >= 161f - Eps || Corner(p), "inside the line");
            }
            Assert.AreEqual(164f, reachX, Eps);
            Assert.AreEqual(169f, reachY, Eps);
        }

        // Near a corner the line is a quarter circle around the corner's middle.
        static bool Corner(Vec2 p)
        {
            float cx = 140f * Math.Sign(p.X);
            float cy = 145f * Math.Sign(p.Y);
            if (Math.Abs(p.X) < 140f || Math.Abs(p.Y) < 145f) return false;
            float d = (float)Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy));
            return d >= 16f - Eps && d <= 24f + Eps;
        }

        [Test]
        public void TheFirstDash_StartsAfterTheTopLeftCorner_OnTheTopEdge()
        {
            DashedFrame frame = Concept();
            Assert.AreEqual(-140f, frame.Points[0].X, Eps);
            Assert.AreEqual(169f, frame.Points[0].Y, Eps, "outer side first");
            Assert.AreEqual(-140f, frame.Points[1].X, Eps);
            Assert.AreEqual(161f, frame.Points[1].Y, Eps, "then the inner side, one stroke in");
            Assert.AreEqual(-140f + 22f, frame.Points[2 * DashedFrame.PiecesPerDash].X, Eps, "a dash is 22 long");
        }

        [Test]
        public void EveryTriangle_IsClockwise_AndInsideTheMesh()
        {
            DashedFrame frame = Concept();
            Assert.AreEqual(frame.Dashes * DashedFrame.PiecesPerDash * 6, frame.Triangles.Length);
            Assert.AreEqual(frame.Dashes * (DashedFrame.PiecesPerDash + 1) * 2, frame.Points.Length);
            for (int i = 0; i < frame.Triangles.Length; i += 3)
            {
                Vec2 a = frame.Points[frame.Triangles[i]];
                Vec2 b = frame.Points[frame.Triangles[i + 1]];
                Vec2 c = frame.Points[frame.Triangles[i + 2]];
                Assert.Less((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X), 0f, "triangle " + i / 3);
            }
        }

        [Test]
        public void ADashIsOneEvenStrip_NotAFewPointsFarApart()
        {
            DashedFrame frame = Concept();
            float piece = 22f / DashedFrame.PiecesPerDash;
            for (int d = 0; d < frame.Dashes - 1; d++)
            {
                for (int k = 0; k < DashedFrame.PiecesPerDash; k++)
                {
                    int a = (d * (DashedFrame.PiecesPerDash + 1) + k) * 2;
                    Vec2 from = (frame.Points[a] + frame.Points[a + 1]) * 0.5f;
                    Vec2 to = (frame.Points[a + 2] + frame.Points[a + 3]) * 0.5f;
                    Assert.AreEqual(piece, Vec2.Distance(from, to), 0.2f, "dash " + d + " piece " + k);
                }
            }
        }

        [Test]
        public void ASizeThatCannotHoldItsCorner_IsRefused()
        {
            Assert.Throws<ArgumentException>(() => new DashedFrame(40f, 100f, 30f, 8f, 22f, 16f));
            Assert.Throws<ArgumentException>(() => new DashedFrame(328f, 338f, 20f, 0f, 22f, 16f));
            Assert.Throws<ArgumentException>(() => new DashedFrame(328f, 338f, 20f, 8f, 0f, 16f));
        }
    }
}
