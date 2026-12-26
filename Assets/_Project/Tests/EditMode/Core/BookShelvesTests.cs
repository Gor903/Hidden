using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class BookShelvesTests
    {
        const int MostTries = 100000;

        static BookShelves New(ulong seed) => new BookShelves(new LibraryConfig(), seed);

        static int[] Numbers(BookShelves job) => Enumerable.Range(0, job.Total).Select(job.Number).ToArray();

        [Test]
        public void NoBook_StartsInItsPlace_AndNoShelfHasANumberTwice()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                BookShelves job = New(seed);
                Assert.AreEqual(12, job.Total);
                for (int shelf = 0; shelf < job.Shelves; shelf++) CollectionAssert.AllItemsAreUnique(Numbers(job).Skip(shelf * job.PerShelf).Take(job.PerShelf));
                for (int place = 0; place < job.Total; place++) Assert.IsFalse(job.InPlace(place), "seed " + seed);
            }
            CollectionAssert.AreEqual(Numbers(New(1)), Numbers(New(1)));
            CollectionAssert.AreNotEqual(Numbers(New(1)), Numbers(New(2)));
        }

        [Test]
        public void ABook_GoesOnlyToItsOwnPlace_AndStaysThere()
        {
            BookShelves job = New(3);
            int to = job.PlaceOf(0);
            int number = job.Number(0);
            for (int place = 0; place < job.Total; place++)
                if (place != to) Assert.IsFalse(job.Put(0, place), "place " + place);
            CollectionAssert.AreEqual(Numbers(New(3)), Numbers(job));

            Assert.IsTrue(job.Put(0, to));

            Assert.AreEqual(number, job.Number(to));
            Assert.GreaterOrEqual(job.Count, 1);
            for (int place = 0; place < job.Total; place++) Assert.IsFalse(job.Put(to, place), "a book that stands right is not moved");
        }

        // Every seed asks for the same work: five moves on a shelf of six, the last of which puts two books right.
        [Test]
        public void AnyOrderOfMoves_NeedsTenOfThem_AndEndsSorted()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                BookShelves job = New(seed);
                var rng = new Rng(seed);
                int moves = 0;
                for (int tries = 0; tries < MostTries && !job.Done; tries++)
                {
                    int from = rng.Next(job.Total);
                    if (!job.Put(from, job.PlaceOf(from))) continue;
                    moves++;
                    Assert.AreEqual(Enumerable.Range(0, job.Total).Count(job.InPlace), job.Count);
                }
                Assert.IsTrue(job.Done, "seed " + seed);
                Assert.AreEqual(10, moves, "seed " + seed);
                for (int shelf = 0; shelf < job.Shelves; shelf++) CollectionAssert.IsOrdered(Numbers(job).Skip(shelf * job.PerShelf).Take(job.PerShelf));
            }
            Assert.Throws<ArgumentException>(() => new BookShelves(new LibraryConfig { booksPerShelf = 1 }, 1));
        }

        [Test]
        public void APlaceThatIsNotThere_IsNoMove_AndThrowsNothing()
        {
            BookShelves job = New(3);
            foreach (int place in new[] { -1, job.Total, job.Total + 5 })
            {
                Assert.IsFalse(job.Put(place, 0), "from " + place);
                Assert.IsFalse(job.Put(0, place), "to " + place);
            }
            Assert.AreEqual(0, job.Count);
        }
    }
}
