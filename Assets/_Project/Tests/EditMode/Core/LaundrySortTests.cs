using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LaundrySortTests
    {
        static int[] Order(LaundrySort sort) => Enumerable.Range(0, sort.Total).Select(i => (int)sort.KindOf(i)).ToArray();

        [Test]
        public void TwelvePieces_FourOfEachKind_InASeededOrder()
        {
            var sort = new LaundrySort(4, 1);
            Assert.AreEqual(12, sort.Total);
            for (int kind = 0; kind < LaundrySort.Kinds; kind++) Assert.AreEqual(4, Order(sort).Count(k => k == kind));
            CollectionAssert.AreEqual(Order(sort), Order(new LaundrySort(4, 1)));
            CollectionAssert.AreNotEqual(Order(sort), Order(new LaundrySort(4, 2)));
        }

        [Test]
        public void TheWrongBasket_GivesThePieceBack()
        {
            var sort = new LaundrySort(4, 1);
            int piece = sort.At(1);
            var wrong = (ClothesKind)(((int)sort.KindOf(piece) + 1) % LaundrySort.Kinds);

            Assert.IsFalse(sort.Drop(1, wrong));
            Assert.AreEqual(piece, sort.At(1));
            Assert.AreEqual(0, sort.Sorted);
        }

        [Test]
        public void TheRightBasket_TakesIt_AndTheOnesBehindMoveUp()
        {
            var sort = new LaundrySort(4, 1);
            int first = sort.At(0), third = sort.At(2);

            Assert.IsTrue(sort.Drop(1, sort.KindOf(sort.At(1))));

            Assert.AreEqual(first, sort.At(0));
            Assert.AreEqual(third, sort.At(1));
            Assert.AreEqual(1, sort.Sorted);
        }

        [Test]
        public void SortingAll_Ends_AndStopsTheClock()
        {
            var sort = new LaundrySort(4, 1);
            sort.Tick(2f);
            while (!sort.Done) Assert.IsTrue(sort.Drop(0, sort.KindOf(sort.At(0))));
            sort.Tick(5f);

            Assert.AreEqual(12, sort.Sorted);
            Assert.AreEqual(2f, sort.Seconds);
            Assert.AreEqual(-1, sort.At(0));
            Assert.IsFalse(sort.Drop(0, ClothesKind.Guards));
        }
    }
}
