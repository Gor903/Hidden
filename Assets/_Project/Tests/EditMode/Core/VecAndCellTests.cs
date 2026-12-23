using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class VecAndCellTests
    {
        [TestCase(0f)]
        [TestCase(37f)]
        [TestCase(90f)]
        [TestCase(-120f)]
        [TestCase(180f)]
        public void AngleDegrees_RoundTripsFromDegrees(float degrees)
        {
            Assert.AreEqual(0f, Angles.Delta(degrees, Vec2.FromDegrees(degrees).AngleDegrees), 1e-3f);
            Assert.AreEqual(1f, Vec2.FromDegrees(degrees).Length, 1e-5f);
        }

        [Test]
        public void Dot_OfPerpendicularVectors_IsZero()
        {
            Assert.AreEqual(0f, Vec2.Dot(new Vec2(1f, 0f), new Vec2(0f, 5f)), 1e-6f);
            Assert.AreEqual(11f, Vec2.Dot(new Vec2(1f, 2f), new Vec2(3f, 4f)), 1e-6f);
        }

        [Test]
        public void Lerp_AndDistance()
        {
            Vec2 mid = Vec2.Lerp(new Vec2(0f, 0f), new Vec2(4f, 2f), 0.5f);
            Assert.AreEqual(2f, mid.X, 1e-6f);
            Assert.AreEqual(1f, mid.Y, 1e-6f);
            Assert.AreEqual(5f, Vec2.Distance(new Vec2(0f, 0f), new Vec2(3f, 4f)), 1e-5f);
        }

        [Test]
        public void CellOf_FloorsIncludingNegatives()
        {
            Assert.AreEqual(new Cell(2, 3), Cell.Of(new Vec2(2.9f, 3.1f)));
            Assert.AreEqual(new Cell(-1, -1), Cell.Of(new Vec2(-0.1f, -0.9f)));
        }

        [Test]
        public void Cell_CenterIsTheMiddle()
        {
            Assert.AreEqual(2.5f, new Cell(2, 7).Center.X);
            Assert.AreEqual(7.5f, new Cell(2, 7).Center.Y);
        }

        [Test]
        public void Cell_EqualityAndHashing()
        {
            Assert.IsTrue(new Cell(1, 2) == new Cell(1, 2));
            Assert.IsTrue(new Cell(1, 2) != new Cell(2, 1));
            var set = new HashSet<Cell> { new Cell(1, 2), new Cell(1, 2), new Cell(2, 1) };
            Assert.AreEqual(2, set.Count);
        }
    }
}
