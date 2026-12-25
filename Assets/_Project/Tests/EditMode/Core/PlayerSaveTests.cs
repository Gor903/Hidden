using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Clothes and money live in one text, so these check that neither ever writes over the other.
    public class PlayerSaveTests
    {
        MemoryWardrobeStore store;
        PlayerSave save;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryWardrobeStore();
            Reload();
        }

        void Reload(string text = null)
        {
            if (text != null) store.Text = text;
            save = new PlayerSave(store, TestEconomy.Def());
        }

        [Test]
        public void Loading_WritesNothing()
        {
            Assert.AreEqual(0, store.Saves);
            Assert.AreEqual(1, save.Owned(KitItem.Bottle), "the gift is there without a write");
        }

        [Test]
        public void ASaveFromBeforeMoney_GetsTheGiftOnce_AndKeepsTheClothes()
        {
            Reload("1|owned=cap_red|worn=cap_red");
            Assert.AreEqual(1, save.Owned(KitItem.Bottle));

            save.Use(KitItem.Bottle);
            Reload();

            Assert.AreEqual(0, save.Owned(KitItem.Bottle));
            Assert.AreEqual("cap_red", save.Wardrobe.Worn.Cap.Id);
        }

        // Junk longer than anything this build keeps, beside the money and in a money section of its own.
        [TestCase("1|money=cash:95,bottle:2,{0}")]
        [TestCase("1|money={0},cash:95,bottle:2")]
        [TestCase("1|money={0}|money=cash:95,bottle:2")]
        public void AFloodedMoneySection_StillGivesTheMoney_AndIsWrittenBackSmall(string text)
        {
            Reload(string.Format(text, new string('x', 5000)));
            Assert.AreEqual(95, save.Money);
            Assert.AreEqual(2, save.Owned(KitItem.Bottle));
            save.Earn("test", 5);
            Assert.Less(store.Text.Length, 2000);
            Reload();
            Assert.AreEqual(100, save.Money);
        }

        [Test]
        public void Buying_IsOneWrite_WithTheMoneyGoneAndTheItemThere()
        {
            Reload("1|owned=|worn=|money=cash:20");
            store.Saves = 0;

            Assert.IsTrue(save.Buy(KitItem.Bottle));

            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("money=cash:" + (20 - TestEconomy.BottlePrice) + ",bottle:1", store.Text);
        }

        [Test]
        public void ARefusedAction_WritesNothing_AndSaysNothing()
        {
            Reload("1|money=cash:0");
            store.Saves = 0;
            save.Changed += () => Assert.Fail("nothing changed");

            Assert.IsFalse(save.Buy(KitItem.Bottle));
            Assert.IsFalse(save.Use(KitItem.Bottle));
            Assert.IsFalse(save.Take(KitItem.Bottle));
            Assert.IsFalse(save.Leave(KitItem.Bottle));
            Assert.IsFalse(save.Earn("laundry", 0));
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void Earn_TakesAnySource_AndTellsWhatArrived()
        {
            Reload("1|money=cash:990");
            store.Saves = 0;
            string heard = null;
            save.Earned += (source, amount) => heard = source + " " + amount + " " + store.Saves;

            Assert.IsTrue(save.Earn("a_payer_of_later", 25));

            Assert.AreEqual("a_payer_of_later 10 1", heard, "the limit cuts it, and it is saved before anyone hears");
            Assert.AreEqual(1000, save.Money);
        }

        [Test]
        public void TheShopAndTheKit_NeverUndoEachOther()
        {
            Reload("1|owned=|worn=|money=cash:100");
            var shop = new ShopModel(save, new EditorPurchaseService());
            var kit = new KitModel(save);

            shop.Tap("cap_red");
            shop.Press();
            kit.Tap(KitItem.Shock);
            kit.Press();
            shop.Tap("cap_gold");
            shop.Press();
            save.Use(KitItem.Shock);

            Reload();
            Assert.IsTrue(save.Wardrobe.Owns("cap_red") && save.Wardrobe.Owns("cap_gold"));
            Assert.AreEqual(100 - TestEconomy.ShockPrice, save.Money);
            Assert.AreEqual(0, save.Owned(KitItem.Shock));
        }

        [Test]
        public void JunkBeforeTheMoney_DoesNotPushItOut()
        {
            string junk = string.Concat(Enumerable.Range(0, 5000).Select(i => "|junk" + i + "=" + i));
            Reload("1" + junk + "|money=cash:70,shock:2");
            Assert.AreEqual(70, save.Money);
            Assert.AreEqual(2, save.Owned(KitItem.Shock));
        }

        [Test]
        public void ASplitMoneySection_IsReadWhole()
        {
            Reload("1|money=cash:7|owned=cap_red|money=shock:2");
            Assert.AreEqual(7, save.Money);
            Assert.AreEqual(2, save.Owned(KitItem.Shock));
        }

        [Test]
        public void AnyTruncation_StillLoads()
        {
            const string whole = "1|owned=cap_red|worn=cap_red|money=cash:95,bottle:2,shock:1,take:bottle.shock|levels=level01.unseen";
            for (int length = 0; length <= whole.Length; length++)
            {
                Reload(whole.Substring(0, length));
                Assert.DoesNotThrow(save.Write, "cut at " + length);
            }
            Assert.AreEqual(95, save.Money);
        }

        [Test]
        public void Winning_SavesMoneyAndMarks_InOneWrite()
        {
            Reload("1|money=cash:20");
            store.Saves = 0;

            save.Win("level01", 35, new[] { "unseen", "hearts" });

            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("cash:55", store.Text);
            StringAssert.Contains("levels=level01.unseen.hearts", store.Text);
            Assert.IsTrue(save.HasWon("level01"));
            Assert.IsTrue(save.WasPaid("level01", "hearts"));
            Assert.IsFalse(save.WasPaid("level01", "fast"));
        }

        [Test]
        public void WinningNothing_StillMarksTheLevel()
        {
            store.Saves = 0;
            int heard = 0;
            save.Earned += (source, amount) => heard++;

            save.Win("level01", 0, new string[0]);

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(0, heard);
            Reload();
            Assert.IsTrue(save.HasWon("level01"));
        }

        [Test]
        public void AnOldSave_HasWonNothing_AndKeepsItsClothes()
        {
            Reload("1|owned=cap_red|worn=cap_red|money=cash:40");
            Assert.IsFalse(save.HasWon("level01"));
            Assert.AreEqual(40, save.Money);
            Assert.AreEqual("cap_red", save.Wardrobe.Worn.Cap.Id);
            save.Write();
            StringAssert.DoesNotContain("levels=", store.Text);
        }

        [Test]
        public void BuyingAfterAWin_KeepsTheMarks()
        {
            Reload("1|money=cash:20");
            save.Win("level01", 0, new[] { "fast" });

            Assert.IsTrue(save.Buy(KitItem.Bottle));

            Reload();
            Assert.IsTrue(save.WasPaid("level01", "fast"));
            Assert.AreEqual(20 - TestEconomy.BottlePrice, save.Money);
        }
    }
}
