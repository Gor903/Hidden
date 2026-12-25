using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The test economy pays 2 to 7 for the first six gifts and 30 for the seventh.
    public class DailyGiftTests
    {
        sealed class Days : IDaySource
        {
            public int? Today { get; set; }
        }

        static PlayerSave New(MemoryWardrobeStore store, IDaySource days) => new PlayerSave(store, TestEconomy.Def(), days);

        [Test]
        public void OneGiftADay_TheSeventhIsTheBigOne()
        {
            var days = new Days();
            PlayerSave save = New(new MemoryWardrobeStore { Text = "1|money=cash:0" }, days);
            var paid = new List<int>();
            for (int day = 10; day < 18; day++)
            {
                days.Today = day;
                int before = save.Money;
                Assert.AreEqual(GiftState.Ready, save.Gift);
                Assert.IsTrue(save.TakeGift());
                Assert.IsFalse(save.TakeGift(), "a second tap");
                Assert.AreEqual(GiftState.Taken, save.Gift);
                paid.Add(save.Money - before);
            }
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6, 7, 30, 2 }, paid);
        }

        [Test]
        public void WithNoDay_NothingIsGiven_AndTheGiftIsThereOnceTheDayIsKnown()
        {
            var store = new MemoryWardrobeStore { Text = "1|money=cash:0|gift=day:10,next:2" };
            var days = new Days();
            PlayerSave save = New(store, days);
            Assert.AreEqual(GiftState.NoDay, save.Gift);
            Assert.IsFalse(save.TakeGift());
            Assert.AreEqual(0, store.Saves);

            days.Today = 9;
            Assert.IsFalse(save.TakeGift(), "an earlier day");
            days.Today = 30;
            Assert.AreEqual(2, save.GiftIndex);
            Assert.IsTrue(save.TakeGift());
            Assert.AreEqual(4, save.Money);
        }

        [Test]
        public void TheMoneyAndTheDay_AreOneWrite_AndTheRestOfTheSaveStays()
        {
            var store = new MemoryWardrobeStore { Text = "1|owned=cap_red|worn=cap_red|money=cash:5|levels=level01.unseen|jobs=day:3,laundry:1|lent=slick:20" };
            PlayerSave save = New(store, new Days { Today = 4 });
            GiftState seen = GiftState.Ready;
            save.Changed += () => seen = save.Gift;

            Assert.IsTrue(save.TakeGift());

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual("1|owned=cap_red|worn=cap_red|money=cash:7|levels=level01.unseen|jobs=day:3,laundry:1|gift=day:4,next:1|lent=slick:20", store.Text);
            Assert.AreEqual(GiftState.Taken, seen, "whoever hears of the money already sees the gift gone");
            Assert.AreEqual(GiftState.Taken, New(store, new Days { Today = 4 }).Gift, "after a restart too");
        }

        [Test]
        public void AFullWallet_StillUsesTheDay()
        {
            var store = new MemoryWardrobeStore { Text = "1|money=cash:1000" };
            Assert.IsTrue(New(store, new Days { Today = 4 }).TakeGift());
            StringAssert.Contains("cash:1000|gift=day:4,next:1", store.Text);
            Assert.AreEqual(1, store.Saves);
        }

        [Test]
        public void TheShippedAmountsShape_IsChecked()
        {
            foreach (int[] broken in new[] { null, new int[0], new[] { 1, 1, 1, 1, 1, 1 }, new[] { 1, 1, 1, 0, 1, 1, 1 } })
            {
                EconomyDef def = TestEconomy.Def();
                def.dailyGift = broken;
                Assert.IsTrue(def.Validate().Any(p => p.Contains("dailyGift")));
            }
        }
    }
}
