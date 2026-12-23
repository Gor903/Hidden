using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class RngTests
    {
        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new Rng(42);
            var b = new Rng(42);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextULong(), b.NextULong());
        }

        [Test]
        public void DifferentSeeds_Differ()
        {
            Assert.AreNotEqual(new Rng(1).NextULong(), new Rng(2).NextULong());
        }

        [Test]
        public void RangeFloat_StaysInside()
        {
            var rng = new Rng(7);
            for (int i = 0; i < 1000; i++)
            {
                float v = rng.Range(-2.5f, 4f);
                Assert.GreaterOrEqual(v, -2.5f);
                Assert.LessOrEqual(v, 4f);
            }
        }

        // Pinned so a seed means the same level on every runtime, now and after any refactor.
        [Test]
        public void Seed1_FirstValues_AreFixed()
        {
            var rng = new Rng(1);
            Assert.AreEqual(13757245211066428519UL, rng.NextULong());
            Assert.AreEqual(17911839290282890590UL, rng.NextULong());
            Assert.AreEqual(8196980753821780235UL, rng.NextULong());
        }
    }
}
