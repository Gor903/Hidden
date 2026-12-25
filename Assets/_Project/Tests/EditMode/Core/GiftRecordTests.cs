using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class GiftRecordTests
    {
        [Test]
        public void OnlyALaterDay_HasAGift()
        {
            GiftRecord record = GiftRecord.Load("day:12,next:3");
            Assert.AreEqual(GiftState.NoDay, record.StateOn(null));
            Assert.AreEqual(GiftState.Taken, record.StateOn(11));
            Assert.AreEqual(GiftState.Taken, record.StateOn(12));
            Assert.AreEqual(GiftState.Ready, record.StateOn(13));

            Assert.IsFalse(record.Take(11));
            Assert.IsFalse(record.Take(12));
            Assert.AreEqual("day:12,next:3", record.Save());
            Assert.IsTrue(record.Take(13));
            Assert.AreEqual("day:13,next:4", record.Save());
        }

        [Test]
        public void TheIndex_IsTheTakenGiftForItsDay_ThenTheNext_AndMissedDaysChangeNothing()
        {
            var record = new GiftRecord();
            int[] days = { 0, 1, 5, 6, 40, 41, 42, 43 };
            int[] seen = days.Select(day =>
            {
                int coming = record.IndexOn(day);
                Assert.IsTrue(record.Take(day));
                Assert.AreEqual(coming, record.IndexOn(day), "still about the one just taken");
                return coming;
            }).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 0 }, seen);
            Assert.AreEqual(1, record.IndexOn(null));
        }

        [TestCase(null, "")]
        [TestCase("", "")]
        [TestCase("day", "")]
        [TestCase("day:-1,next:x,:3,DAY:2", "")]
        [TestCase("day:3,day:7,next:2,polo:1", "day:7,next:2")]
        [TestCase("day:9,next:7", "day:9")]
        [TestCase("day:9,next:2147483647", "day:9,next:1")]
        [TestCase("day:99999999999,next:4", "next:4")]
        public void ADamagedText_LosesOnlyWhatIsDamaged(string text, string saved)
        {
            Assert.AreEqual(saved, GiftRecord.Load(text).Save());
        }
    }
}
