using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PlateStampTests
    {
        static PlateStamp New(ulong seed, int plates = 12) => new PlateStamp(new WorkshopConfig { plates = plates }, seed);

        static int[] Numbers(PlateStamp job) => Enumerable.Range(0, job.Total).Select(job.Number).ToArray();

        [Test]
        public void EveryPlate_HasAThreeDigitNumberOfItsOwn_FromTheSeed()
        {
            for (ulong seed = 0; seed < 100; seed++)
            {
                int[] numbers = Numbers(New(seed));
                CollectionAssert.AllItemsAreUnique(numbers);
                Assert.IsTrue(numbers.All(n => n >= 100 && n <= 999));
            }
            CollectionAssert.AreEqual(Numbers(New(1)), Numbers(New(1)));
            CollectionAssert.AreNotEqual(Numbers(New(1)), Numbers(New(2)));
            Assert.Throws<ArgumentException>(() => New(1, 0));
        }

        [Test]
        public void OnlyTheLowestLeft_CanBeStamped_UntilAllAre()
        {
            PlateStamp job = New(5);
            int[] order = Enumerable.Range(0, job.Total).OrderBy(job.Number).ToArray();
            for (int i = 0; i < order.Length; i++)
            {
                for (int later = i + 1; later < order.Length; later++) Assert.IsFalse(job.Stamp(order[later]));
                if (i > 0) Assert.IsFalse(job.Stamp(order[i - 1]), "never twice");
                Assert.AreEqual(i, job.Count);
                Assert.AreEqual(order[i], job.Next);
                Assert.IsTrue(job.Stamp(order[i]));
                Assert.IsTrue(job.Stamped(order[i]));
                Assert.AreEqual(job.Number(order[i]), job.Last);
            }
            Assert.IsTrue(job.Done);
            Assert.AreEqual(-1, job.Next);
            Assert.IsFalse(job.Stamp(-1));
        }
    }
}
