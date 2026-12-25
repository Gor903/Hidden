using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LevelRecordTests
    {
        [Test]
        public void SaveThenLoad_KeepsWinsAndPaidRewards()
        {
            var record = new LevelRecord();
            record.Win("level01");
            record.Pay("level01", "unseen");
            record.Pay("level01", "fast");
            record.Win("level02");

            string text = record.Save();
            LevelRecord loaded = LevelRecord.Load(text);

            Assert.AreEqual("level01.unseen.fast,level02", text);
            Assert.IsTrue(loaded.Won("level01") && loaded.Won("level02"));
            Assert.IsTrue(loaded.Paid("level01", "fast"));
            Assert.IsFalse(loaded.Paid("level01", "hearts"));
            Assert.IsFalse(loaded.Paid("level02", "unseen"));
            Assert.IsFalse(loaded.Won("level03"));
        }

        [Test]
        public void ALevelListedTwice_KeepsBoth()
        {
            LevelRecord loaded = LevelRecord.Load("level01.unseen,level02,level01.hearts");
            Assert.IsTrue(loaded.Paid("level01", "unseen"));
            Assert.IsTrue(loaded.Paid("level01", "hearts"));
            Assert.AreEqual("level01.unseen.hearts,level02", loaded.Save());
        }

        [Test]
        public void UnknownNames_AreKept()
        {
            LevelRecord loaded = LevelRecord.Load("level99.future_reward");
            Assert.IsTrue(loaded.Paid("level99", "future_reward"));
            Assert.AreEqual("level99.future_reward", loaded.Save());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(",,")]
        [TestCase("..")]
        [TestCase("A B")]
        public void Junk_IsDropped_AndNeverThrows(string text)
        {
            LevelRecord loaded = null;
            Assert.DoesNotThrow(() => loaded = LevelRecord.Load(text));
            Assert.AreEqual("", loaded.Save());
        }

        [Test]
        public void AVeryLongText_IsCutSmall_AndNeverThrows()
        {
            LevelRecord loaded = null;
            Assert.DoesNotThrow(() => loaded = LevelRecord.Load(new string('a', 5000)));
            Assert.AreEqual("", loaded.Save());
            Assert.DoesNotThrow(() => LevelRecord.Load(string.Join(",", new string('a', 10), new string('b', 5000))));
        }

        [Test]
        public void NothingIsPaid_ForALevelNotWon()
        {
            var record = new LevelRecord();
            record.Pay("level01", "unseen");
            Assert.IsFalse(record.Won("level01"));
            Assert.IsFalse(record.Paid("level01", "unseen"));
            Assert.AreEqual("", record.Save());
        }
    }
}
