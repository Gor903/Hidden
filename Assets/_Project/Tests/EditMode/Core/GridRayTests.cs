using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class GridRayTests
    {
        // Open 8x6 room, a wall block at x=3..4,y=2..3 and a crate at (2,4).
        static GridMap Room() => GridMap.Parse(new[]
        {
            "########",
            "#.C....#",
            "#..##..#",
            "#..##..#",
            "#......#",
            "########",
        });

        const float Eps = 1e-3f;

        [Test]
        public void Cast_StopsAtTheWallFace()
        {
            // Row y=4 is "#.C....#": from (3.5,4.5) going +x the wall face is at x=7.
            Assert.AreEqual(3.5f, GridRay.Cast(Room(), new Vec2(3.5f, 4.5f), new Vec2(1f, 0f), 10f), Eps);
        }

        [Test]
        public void Cast_ReturnsMaxWhenNothingIsHit()
        {
            Assert.AreEqual(2f, GridRay.Cast(Room(), new Vec2(3.5f, 4.5f), new Vec2(1f, 0f), 2f), Eps);
        }

        [Test]
        public void Cast_AxisAligned_Vertical()
        {
            // Column x=1 is floor from y=1 to y=4, between the walls at y=0 and y=5.
            Assert.AreEqual(2.5f, GridRay.Cast(Room(), new Vec2(1.5f, 3.5f), new Vec2(0f, -1f), 10f), Eps);
            Assert.AreEqual(1.5f, GridRay.Cast(Room(), new Vec2(1.5f, 3.5f), new Vec2(0f, 1f), 10f), Eps);
        }

        [Test]
        public void Cast_Diagonal_HitsTheFirstBlockedCell()
        {
            float s = (float)System.Math.Sqrt(0.5);
            // From (1.5,1.5) going up-right the line reaches the wall block at x=3 (t = 1.5 * sqrt2).
            float expected = 1.5f * (float)System.Math.Sqrt(2.0);
            Assert.AreEqual(expected, GridRay.Cast(Room(), new Vec2(1.5f, 1.5f), new Vec2(s, s), 10f), Eps);
        }

        [Test]
        public void Cast_Diagonal_NegativeDirection()
        {
            float s = (float)System.Math.Sqrt(0.5);
            // From (6.25,4.5) going down-left the line enters the block cell (4,3) at x=5, after 1.25 units of x.
            float expected = 1.25f * (float)System.Math.Sqrt(2.0);
            Assert.AreEqual(expected, GridRay.Cast(Room(), new Vec2(6.25f, 4.5f), new Vec2(-s, -s), 20f), Eps);
        }

        [Test]
        public void Cast_OriginNearAWall()
        {
            Assert.AreEqual(0.02f, GridRay.Cast(Room(), new Vec2(1.02f, 3.5f), new Vec2(-1f, 0f), 5f), Eps);
        }

        [Test]
        public void Cast_OriginInsideABlockedCell_IsZero()
        {
            Assert.AreEqual(0f, GridRay.Cast(Room(), new Vec2(0.5f, 0.5f), new Vec2(1f, 0f), 5f), Eps);
        }

        [Test]
        public void Cast_CrateBlocks()
        {
            // The crate at (2,4) sits in row y=4: from (4.5,4.5) going -x the face is at x=3.
            Assert.AreEqual(1.5f, GridRay.Cast(Room(), new Vec2(4.5f, 4.5f), new Vec2(-1f, 0f), 10f), Eps);
        }

        [Test]
        public void HasLine_OpenFloor()
        {
            Assert.IsTrue(GridRay.HasLine(Room(), new Vec2(1.5f, 1.5f), new Vec2(6.5f, 1.5f)));
        }

        [Test]
        public void HasLine_NotThroughAWall()
        {
            Assert.IsFalse(GridRay.HasLine(Room(), new Vec2(2.5f, 2.5f), new Vec2(5.5f, 2.5f)));
        }

        [Test]
        public void HasLine_NotThroughACrate()
        {
            Assert.IsFalse(GridRay.HasLine(Room(), new Vec2(1.5f, 4.5f), new Vec2(3.5f, 4.5f)));
        }

        [Test]
        public void HasLine_IsSymmetric()
        {
            var map = Room();
            var a = new Vec2(1.5f, 1.5f);
            var b = new Vec2(5.5f, 4.5f);
            Assert.AreEqual(GridRay.HasLine(map, a, b), GridRay.HasLine(map, b, a));
        }

        // One blocked cell; the lines tested pass exactly through one of its corners.
        static GridMap Pillar() => GridMap.Parse(new[]
        {
            "#####",
            "#...#",
            "#.#.#",
            "#...#",
            "#####",
        });

        [TestCase(1.5f, 2.5f, 2.5f, 1.5f)]
        [TestCase(2.5f, 1.5f, 3.5f, 2.5f)]
        [TestCase(3.5f, 2.5f, 2.5f, 3.5f)]
        [TestCase(2.5f, 3.5f, 1.5f, 2.5f)]
        public void HasLine_GrazingACorner_IsClear_BothWays_AndUnderRounding(float ax, float ay, float bx, float by)
        {
            var a = new Vec2(ax, ay);
            var b = new Vec2(bx, by);
            foreach (float nudge in new[] { 0f, 3e-6f, -3e-6f, 1e-4f, -1e-4f })
            {
                var moved = new Vec2(b.X + nudge, b.Y);
                Assert.IsTrue(GridRay.HasLine(Pillar(), a, moved), "there, nudged " + nudge);
                Assert.IsTrue(GridRay.HasLine(Pillar(), moved, a), "back, nudged " + nudge);
            }
        }

        [Test]
        public void HasLine_CuttingIntoACorner_IsBlocked()
        {
            Assert.IsFalse(GridRay.HasLine(Pillar(), new Vec2(1.5f, 2.6f), new Vec2(2.6f, 1.5f)));
        }

        [Test]
        public void HasLine_BetweenTwoBlockedCellsTouchingAtACorner_IsBlocked()
        {
            var map = GridMap.Parse(new[] { "####", "#.##", "##.#", "####" });
            Assert.IsFalse(GridRay.HasLine(map, new Vec2(1.5f, 2.5f), new Vec2(2.5f, 1.5f)));
            Assert.IsFalse(GridRay.HasLine(map, new Vec2(2.5f, 1.5f), new Vec2(1.5f, 2.5f)));
        }

        [Test]
        public void HasLine_SamePointInOpenCell()
        {
            Assert.IsTrue(GridRay.HasLine(Room(), new Vec2(1.5f, 1.5f), new Vec2(1.5f, 1.5f)));
        }

        [Test]
        public void HasLine_SamePointInWall_IsFalse()
        {
            Assert.IsFalse(GridRay.HasLine(Room(), new Vec2(0.5f, 0.5f), new Vec2(0.5f, 0.5f)));
        }
    }
}
