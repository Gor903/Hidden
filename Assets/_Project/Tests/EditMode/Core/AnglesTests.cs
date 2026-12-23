using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class AnglesTests
    {
        [TestCase(0f, 0f)]
        [TestCase(190f, -170f)]
        [TestCase(-190f, 170f)]
        [TestCase(360f, 0f)]
        [TestCase(720f + 45f, 45f)]
        [TestCase(180f, 180f)]
        [TestCase(-180f, 180f)]
        public void Wrap_LandsInHalfOpenRange(float input, float expected)
        {
            Assert.AreEqual(expected, Angles.Wrap(input), 1e-3f);
        }

        [TestCase(10f, 30f, 20f)]
        [TestCase(350f, 10f, 20f)]
        [TestCase(10f, 350f, -20f)]
        [TestCase(0f, 180f, 180f)]
        public void Delta_TakesTheShortWay(float from, float to, float expected)
        {
            Assert.AreEqual(expected, Angles.Delta(from, to), 1e-3f);
        }

        [Test]
        public void MoveTowards_StopsAtTarget()
        {
            Assert.AreEqual(30f, Angles.MoveTowards(10f, 30f, 50f), 1e-3f);
        }

        [Test]
        public void MoveTowards_LimitedByMaxStep()
        {
            Assert.AreEqual(20f, Angles.MoveTowards(10f, 90f, 10f), 1e-3f);
        }

        [Test]
        public void MoveTowards_CrossesTheSeamTheShortWay()
        {
            Assert.AreEqual(-175f, Angles.MoveTowards(175f, -170f, 10f), 1e-3f);
        }
    }
}
