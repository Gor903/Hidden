using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // What keeps a purchase from paying twice, however often the store tells of it.
    public class PaidRecordTests
    {
        const string Small = "money_small";
        const string Large = "money_large";

        [Test]
        public void AToken_IsNewOnlyOnce_AlsoAfterARoundTrip()
        {
            var record = new PaidRecord();
            Assert.IsTrue(record.Add(Small, "foobar"));
            Assert.IsFalse(record.Add(Small, "foobar"));
            Assert.IsTrue(record.Add(Large, "other"));

            string text = record.Save();
            PaidRecord loaded = PaidRecord.Load(text);

            // The published FNV-1a value of "foobar", so a changed hash cannot forget what old saves paid.
            StringAssert.StartsWith("money_small:85944171f73967e8,money_large:", text);
            Assert.AreEqual(text, loaded.Save());
            Assert.IsFalse(loaded.Add(Small, "foobar"));
            Assert.IsFalse(loaded.Add(Large, "other"));
            Assert.IsTrue(loaded.Add(Small, "third"));
        }

        [Test]
        public void ARealToken_IsLongAndHoldsSeparators_AndStillFits()
        {
            var record = new PaidRecord();
            string token = "opaque.AO-J1Oz|,:=;" + new string('x', 500);
            Assert.IsTrue(record.Add(Small, token));
            Assert.AreEqual(Small.Length + 1 + 16, record.Save().Length);
            Assert.IsFalse(PaidRecord.Load(record.Save()).Add(Small, token));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(",,::,")]
        [TestCase("noise")]
        [TestCase("money_small:")]
        [TestCase(":85944171f73967e8")]
        [TestCase("money_small:85944171f73967e")]
        [TestCase("money_small:85944171f73967e80")]
        [TestCase("money_small:85944171F73967E8")]
        [TestCase("money_small:85944171f73967eg")]
        [TestCase("money small:85944171f73967e8")]
        [TestCase("money_small:85944171f73967e8:1")]
        public void ADamagedEntry_IsDropped_AndCostsTheOthersNothing(string damaged)
        {
            Assert.AreEqual("", PaidRecord.Load(damaged).Save());

            var record = new PaidRecord();
            record.Add(Large, "kept");
            string whole = record.Save();
            Assert.AreEqual(whole, PaidRecord.Load(damaged + "," + whole).Save());
            Assert.AreEqual(whole, PaidRecord.Load(whole + "," + damaged + "," + whole).Save());
        }

        [Test]
        public void ItKeepsTheNewestFourOfAProduct()
        {
            var record = new PaidRecord();
            for (int i = 0; i < 6; i++) Assert.IsTrue(record.Add(Small, "token" + i));
            record = PaidRecord.Load(record.Save());
            Assert.AreEqual(4, record.Save().Split(',').Length);
            for (int i = 2; i < 6; i++) Assert.IsFalse(record.Add(Small, "token" + i), "token" + i);
        }

        [Test]
        public void ItKeepsTheNewestFortyEightInAll_AndTheyFitTheirSection()
        {
            var record = new PaidRecord();
            string Product(int i) => "p" + i.ToString("00") + new string('x', 61);
            for (int i = 0; i < 15; i++)
                for (int n = 0; n < 4; n++) record.Add(Product(i), i + "." + n);

            string text = record.Save();
            Assert.AreEqual(48, text.Split(',').Length);
            Assert.LessOrEqual(text.Length, 4096);
            StringAssert.StartsWith(Product(3) + ":", text);
            string saved = new Wardrobe { Paid = text }.Save();
            Assert.AreEqual(text, Wardrobe.Load(saved).Paid);
        }

        [Test]
        public void APurchaseStuckOnOneProduct_OutlivesAHundredOfAnother()
        {
            var record = new PaidRecord();
            record.Add(Large, "stuck");
            for (int i = 0; i < 100; i++) record.Add(Small, "token" + i);
            Assert.IsFalse(PaidRecord.Load(record.Save()).Add(Large, "stuck"));
        }

        [Test]
        public void AHostileText_StaysSmall()
        {
            string text = string.Join(",", Enumerable.Range(0, 5000).Select(i => "p" + i + ":" + i.ToString("x16")));
            Assert.AreEqual(48, PaidRecord.Load(text).Save().Split(',').Length);
        }

        // Quietly saying yes or no here would pay twice or not at all.
        [TestCase("Money", "token")]
        [TestCase("", "token")]
        [TestCase(null, "token")]
        [TestCase("p1234567890123456789012345678901234567890123456789012345678901234", "token")]
        [TestCase("money_small", "")]
        [TestCase("money_small", null)]
        public void WhatItCannotHold_IsRefusedLoudly(string product, string token)
        {
            Assert.Throws<ArgumentException>(() => new PaidRecord().Add(product, token));
        }
    }
}
