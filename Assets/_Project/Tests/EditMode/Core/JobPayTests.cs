using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The test economy pays 3 for the laundry twice a day, then a quarter of it.
    public class JobPayTests
    {
        const string Laundry = JobCatalogue.Laundry;

        sealed class Days : IDaySource
        {
            public int? Today { get; set; }
        }

        static PlayerSave New(MemoryWardrobeStore store, IDaySource days = null) => new PlayerSave(store, TestEconomy.Def(), days);

        [Test]
        public void FullPay_AFewTimes_ThenLess_AndADayStartsOver()
        {
            var days = new Days { Today = 4 };
            PlayerSave save = New(new MemoryWardrobeStore { Text = "1|money=cash:0" }, days);

            Assert.AreEqual(3, save.JobPay(Laundry));
            CollectionAssert.AreEqual(new[] { 3, 3, 1, 1 }, Enumerable.Range(0, 4).Select(_ => save.FinishJob(Laundry)));
            Assert.AreEqual(8, save.Money);
            Assert.AreEqual(8, save.JobPay("mail_room"), "each job counts alone");

            days.Today = 3;
            Assert.AreEqual(1, save.JobPay(Laundry));
            days.Today = null;
            Assert.AreEqual(1, save.JobPay(Laundry));
            days.Today = 5;
            Assert.AreEqual(3, save.JobPay(Laundry));
        }

        [Test]
        public void WithNoKnownDay_TheCountOutlivesTheGame()
        {
            var store = new MemoryWardrobeStore { Text = "1|money=cash:0" };
            New(store).FinishJob(Laundry);
            New(store).FinishJob(Laundry);
            Assert.AreEqual(1, New(store).JobPay(Laundry));
        }

        [Test]
        public void TheMoneyAndTheCount_AreOneWrite_AndTheRestOfTheSaveStays()
        {
            var store = new MemoryWardrobeStore { Text = "1|owned=cap_red|worn=cap_red|money=cash:5|levels=level01.unseen|lent=slick:20" };
            PlayerSave save = New(store);
            var earned = new List<string>();
            save.Earned += (source, amount) => earned.Add(source + ":" + amount);

            save.FinishJob(Laundry);

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual("1|owned=cap_red|worn=cap_red|money=cash:8|levels=level01.unseen|jobs=laundry:1|lent=slick:20", store.Text);
            CollectionAssert.AreEqual(new[] { "laundry:3" }, earned);
        }

        [Test]
        public void AFullWallet_StillCountsTheJob()
        {
            var store = new MemoryWardrobeStore { Text = "1|money=cash:1000" };
            New(store).FinishJob(Laundry);
            StringAssert.Contains("jobs=laundry:1", store.Text);
            Assert.AreEqual(1, store.Saves);
        }

        [Test]
        public void EveryJob_HasAPay_AndTheReadyOnesAreListed()
        {
            Assert.AreEqual(8, JobCatalogue.All.Count);
            CollectionAssert.AreEqual(new[] { "laundry", "dishes", "workshop", "cooking", "mail_room", "library", "garden", "cleaning" }, JobCatalogue.Ready);
            foreach (JobDef job in JobCatalogue.All) Assert.IsTrue(LevelRecord.CanHold(job.Id) && job.Id != "day", job.Id);
        }

        [Test]
        public void ABrokenJobList_NamesEveryProblem()
        {
            EconomyDef def = TestEconomy.Def();
            def.jobs = new[] { new PayDef { id = "laundry", pay = 1 }, new PayDef { id = "laundry", pay = 1 }, new PayDef { id = "mining", pay = 1 } };
            string problems = string.Join("\n", def.Validate());
            foreach (string part in new[] { "'laundry' is listed twice", "unknown id 'mining'", "no pay for 'dishes'" }) StringAssert.Contains(part, problems);
        }
    }
}
