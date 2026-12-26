using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class MailSortTests
    {
        static MailSort New(ulong seed, int letters = 12) => new MailSort(new MailConfig { letters = letters }, seed);

        static int[] Order(MailSort mail) => Enumerable.Range(0, mail.Total).Select(mail.At).ToArray();

        [Test]
        public void EveryCell_GetsALetter_BeforeAnyGetsASecond()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                int[] order = Order(New(seed));
                CollectionAssert.AreEquivalent(Enumerable.Range(0, MailSort.Holes), order.Take(MailSort.Holes));
                CollectionAssert.AllItemsAreUnique(order.Skip(MailSort.Holes));
            }
            CollectionAssert.AreEqual(Order(New(1)), Order(New(1)));
            CollectionAssert.AreNotEqual(Order(New(1)), Order(New(2)));
        }

        [Test]
        public void TheWrongHole_KeepsTheLetterOnTop()
        {
            MailSort mail = New(3);
            int hole = mail.At(0);
            Assert.IsFalse(mail.Drop((hole + 1) % MailSort.Holes));
            Assert.IsFalse(mail.Drop(-1));
            Assert.AreEqual(hole, mail.At(0));
            Assert.AreEqual(0, mail.Count);
        }

        [Test]
        public void TheLastLetter_Ends_AndStopsTheClock()
        {
            MailSort mail = New(3);
            mail.Tick(2f);
            while (!mail.Done) Assert.IsTrue(mail.Drop(mail.At(0)));
            mail.Tick(5f);
            Assert.AreEqual(12, mail.Count);
            Assert.AreEqual(12, Enumerable.Range(0, MailSort.Holes).Sum(mail.Posted));
            Assert.IsTrue(Enumerable.Range(0, MailSort.Holes).All(hole => mail.Posted(hole) > 0));
            Assert.AreEqual(2, mail.ClockSeconds);
            Assert.AreEqual(-1, mail.At(0));
            Assert.IsFalse(mail.Drop(-1), "nothing is left to drop");
            Assert.IsFalse(mail.TimeUp);
            Assert.Throws<ArgumentException>(() => New(1, 0));
        }
    }
}
