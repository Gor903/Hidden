using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class JobRecordTests
    {
        [Test]
        public void ADay_StartsTheCountsOver_ButAnUnknownOrEarlierOneDoesNot()
        {
            JobRecord record = JobRecord.Load("day:12,laundry:2");

            Assert.AreEqual(2, record.Done("laundry", null));
            Assert.AreEqual(2, record.Done("laundry", 11));
            Assert.AreEqual(2, record.Done("laundry", 12));
            Assert.AreEqual(0, record.Done("laundry", 13));
            Assert.AreEqual("day:12,laundry:2", record.Save(), "asking changes nothing");

            record.Finish("laundry", 11);
            Assert.AreEqual("day:12,laundry:3", record.Save());
            record.Finish("dishes", 13);
            Assert.AreEqual("day:13,dishes:1", record.Save());
        }

        [Test]
        public void TheFirstKnownDay_StartsOver()
        {
            JobRecord record = JobRecord.Load("laundry:8");
            record.Finish("laundry", null);
            Assert.AreEqual("laundry:9", record.Save());
            record.Finish("laundry", 0);
            Assert.AreEqual("day:0,laundry:1", record.Save());
        }

        [TestCase(null, "")]
        [TestCase("", "")]
        [TestCase("laundry", "")]
        [TestCase("laundry:-1,laundry:x,:3,LAUNDRY:2", "")]
        [TestCase("laundry:2,laundry:5,laundry:1", "laundry:5")]
        [TestCase("day:3,day:7,polo:1", "day:7,polo:1")]
        [TestCase("laundry:2147483647", "laundry:9999")]
        [TestCase("day:99999999999,laundry:1", "laundry:1")]
        public void ADamagedText_LosesOnlyWhatIsDamaged(string text, string saved)
        {
            Assert.AreEqual(saved, JobRecord.Load(text).Save());
        }

        [Test]
        public void AHostileText_StaysSmall()
        {
            string text = string.Join(",", Enumerable.Range(0, 5000).Select(i => "job" + i + ":1"));
            Assert.LessOrEqual(JobRecord.Load(text).Save().Length, 2048);
        }
    }
}
