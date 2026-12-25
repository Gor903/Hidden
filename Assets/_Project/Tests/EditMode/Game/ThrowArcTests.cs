using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class ThrowArcTests
    {
        const float Eps = 1e-3f;

        [Test]
        public void ItLeavesTheHand_RisesInTheMiddle_AndLandsOnTheSpot()
        {
            var arc = new ThrowArc(new Vec2(1f, 1f), new Vec2(9f, 1f), 0.6f, 0.37f);
            Assert.AreEqual(1.6f, arc.At(0f).Y, Eps);
            Assert.AreEqual(9f, arc.At(1f).X, Eps);
            Assert.AreEqual(1f, arc.At(1f).Y, Eps);
            Assert.AreEqual(5f, arc.At(0.5f).X, Eps);
            Assert.Greater(arc.At(0.5f).Y, 2.5f);
        }
    }
}
