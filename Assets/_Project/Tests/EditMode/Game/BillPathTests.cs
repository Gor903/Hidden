using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // The way a stolen bill flies and where its amount shows, all in cells.
    public class BillPathTests
    {
        const float Eps = 1e-4f;
        const float MapWidth = 12f;

        static readonly KitViewConfig Look = new KitViewConfig();
        static readonly Vec2 Guard = new Vec2(5f, 5f);

        static void AssertAt(Vec2 expected, Vec2 actual, string what)
        {
            Assert.AreEqual(expected.X, actual.X, Eps, what + " x");
            Assert.AreEqual(expected.Y, actual.Y, Eps, what + " y");
        }

        [Test]
        public void ItStartsAtTheGuard_AndEndsAtThePlayer()
        {
            var player = new Vec2(6f, 4.5f);
            var path = new BillPath(Guard, player, MapWidth, Look);

            AssertAt(new Vec2(Guard.X, Guard.Y + Look.handHeight), path.At(0f, player), "start");
            AssertAt(new Vec2(player.X, player.Y + Look.handHeight), path.At(1f, player), "end");
            var moved = new Vec2(6.5f, 4f);
            AssertAt(new Vec2(moved.X, moved.Y + Look.handHeight), path.At(1f, moved), "it follows the player");
            AssertAt(path.At(0f, player), path.At(-3f, player), "before the start");
            AssertAt(path.At(1f, player), path.At(7f, player), "after the end");
        }

        [Test]
        public void ItGoesAwayFromThePlayer()
        {
            var right = new BillPath(Guard, new Vec2(6f, 5f), MapWidth, Look);
            var left = new BillPath(Guard, new Vec2(4f, 5f), MapWidth, Look);
            var same = new BillPath(Guard, Guard, MapWidth, Look);

            Assert.AreEqual(Guard.X - Look.billSide, right.Beside.X, Eps);
            Assert.AreEqual(Guard.X + Look.billSide, left.Beside.X, Eps);
            Assert.AreEqual(Guard.X - Look.billSide, same.Beside.X, Eps, "a player on the same line counts as to the right");
            Assert.AreEqual(Guard.Y + Look.billRise, right.Beside.Y, Eps);

            var player = new Vec2(6f, 5f);
            float middle = Look.billOutShare + (1f - Look.billInShare - Look.billOutShare) / 2f;
            AssertAt(right.Beside, right.At(middle, player), "it rests beside him");
            AssertAt(right.Beside, right.At(Look.billOutShare, player), "it has arrived");
            AssertAt(right.Beside, right.At(1f - Look.billInShare, player), "it is about to leave");
        }

        [Test]
        public void TheChip_SitsAboveTheBill()
        {
            var path = new BillPath(Guard, new Vec2(6f, 5f), MapWidth, Look);
            Assert.AreEqual(path.Beside.X, path.Chip.X, Eps);
            Assert.AreEqual(Guard.Y + Look.chipRise, path.Chip.Y, Eps);
        }

        [Test]
        public void AtTheEdge_ItStaysOnTheBoard()
        {
            var atLeft = new BillPath(new Vec2(0.3f, 4f), new Vec2(1.2f, 4f), MapWidth, Look);
            var atRight = new BillPath(new Vec2(MapWidth - 0.3f, 4f), new Vec2(MapWidth - 1.5f, 4f), MapWidth, Look);

            Assert.AreEqual(Look.billMargin, atLeft.Beside.X, Eps);
            Assert.AreEqual(MapWidth - Look.billMargin, atRight.Beside.X, Eps);
            Assert.AreEqual(atLeft.Beside.X, atLeft.Chip.X, Eps);
            Assert.AreEqual(atRight.Beside.X, atRight.Chip.X, Eps);
        }

        [Test]
        public void TheNewLookNumbers_AreAboveZero()
        {
            foreach (float value in new[] { Look.gainSeconds, Look.billOutShare, Look.billInShare, Look.billSide, Look.billRise, Look.chipRise,
                         Look.billMargin, Look.billWidth, Look.billTilt, Look.envelopeWidth, Look.envelopeTilt })
                Assert.Greater(value, 0f);
            Assert.Less(Look.billOutShare + Look.billInShare, 1f, "it has to rest somewhere");
        }
    }
}
