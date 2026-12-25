using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class WalletTests
    {
        static EconomyDef economy;

        [SetUp]
        public void SetUp() => economy = TestEconomy.Def();

        static Wallet Load(string text) => Wallet.Load(text, economy);

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("5")]
        [TestCase("cash:,bottle:x")]
        public void NothingReadable_IsANewPlayer_WithTheGiftReadyToUse(string text)
        {
            Wallet wallet = Load(text);

            Assert.AreEqual(0, wallet.Money);
            Assert.AreEqual(1, wallet.Owned(KitItem.Bottle));
            Assert.IsTrue(wallet.Takes(KitItem.Bottle));
        }

        [Test]
        public void TheGift_IsGivenOnce()
        {
            Wallet wallet = Load(null);
            Assert.AreEqual(1, Load(wallet.Save()).Owned(KitItem.Bottle), "saved and loaded, still one");

            wallet.Use(KitItem.Bottle);

            Assert.AreEqual(0, Load(wallet.Save()).Owned(KitItem.Bottle), "and once used it does not come back");
        }

        [Test]
        public void Buy_TakesThePriceAndGivesOne()
        {
            Wallet wallet = Load("cash:20");

            Assert.IsTrue(wallet.Buy(KitItem.Shock));

            Assert.AreEqual(20 - TestEconomy.ShockPrice, wallet.Money);
            Assert.AreEqual(1, wallet.Owned(KitItem.Shock));
            Assert.IsTrue(wallet.Takes(KitItem.Shock), "with room in the kit it is packed at once");
        }

        [Test]
        public void EveryKind_CanBeBought_AndComesBackFromTheSave()
        {
            foreach (KitItemDef def in KitCatalogue.All)
            {
                Wallet wallet = Load("cash:20");
                Assert.IsTrue(wallet.Buy(def.Item), def.Id);
                Assert.AreEqual(20 - economy.Price(def.Item), wallet.Money, def.Id);
                Wallet again = Load(wallet.Save());
                Assert.AreEqual(1, again.Owned(def.Item), def.Id);
                Assert.IsTrue(again.Takes(def.Item), def.Id);
            }
        }

        [Test]
        public void Buy_IsRefused_WhenTooDearOrFull()
        {
            Wallet poor = Load("cash:" + (TestEconomy.BottlePrice - 1));
            Assert.IsFalse(poor.Buy(KitItem.Bottle));
            Assert.AreEqual(TestEconomy.BottlePrice - 1, poor.Money);

            Wallet full = Load("cash:1000,bottle:5");
            Assert.IsFalse(full.Buy(KitItem.Bottle));
            Assert.AreEqual(1000, full.Money);
        }

        [Test]
        public void Add_StopsAtTheMost_AndIgnoresNegatives()
        {
            Wallet wallet = Load("cash:990");
            Assert.IsFalse(wallet.Add(-5));
            Assert.IsFalse(wallet.Add(0));
            Assert.AreEqual(990, wallet.Money);
            Assert.IsTrue(wallet.Add(int.MaxValue));
            Assert.AreEqual(1000, wallet.Money);
            Assert.IsFalse(wallet.Add(1));
        }

        [TestCase("cash:99999999999999999999", int.MaxValue)]
        [TestCase("cash:5000", 5000)]
        [TestCase("cash:95x", 95)]
        [TestCase("cash:3,cash:40", 40)]
        [TestCase("cash:-5,bottle:1", 0)]
        public void Load_NeverLosesReadableMoney(string text, int money)
        {
            Wallet wallet = Load(text);
            Assert.AreEqual(money, wallet.Money);
            Assert.IsFalse(wallet.Add(int.MaxValue) && wallet.Money < money, "a limit lowered later takes nothing away");
            Assert.GreaterOrEqual(wallet.Money, money);
        }

        [Test]
        public void ADamagedField_DoesNotCostTheOthers()
        {
            Wallet wallet = Load("ca\0sh:1,bottle:3,shock:2,take:sho");

            Assert.AreEqual(3, wallet.Owned(KitItem.Bottle));
            Assert.AreEqual(2, wallet.Owned(KitItem.Shock));
            Assert.IsFalse(wallet.Takes(KitItem.Shock));
        }

        [Test]
        public void WhatANewerBuildWrote_IsKept()
        {
            Wallet wallet = Load("cash:5,rope:2,smoke:1,jobs_today:3");
            wallet.Add(1);

            string saved = wallet.Save();

            Assert.AreEqual("cash:6,smoke:1,rope:2,jobs_today:3", saved);
            Assert.AreEqual(saved, Load(saved).Save());
        }

        [Test]
        public void AHostileSave_StaysSmall()
        {
            string junk = string.Join(",", Enumerable.Range(0, 5000).Select(i => "junk" + i));
            Assert.Less(Load("cash:1," + junk).Save().Length, 2000);
        }

        [Test]
        public void TheKit_HoldsTwoKinds_OnlyOwnedOnes()
        {
            Wallet wallet = Load("cash:0,bottle:1,shock:1,smoke:1,take:bottle.bottle.gun.smoke.shock");
            Assert.IsTrue(wallet.Takes(KitItem.Bottle) && wallet.Takes(KitItem.Smoke));
            Assert.IsFalse(wallet.HasRoom);
            Assert.IsFalse(wallet.Takes(KitItem.Gun), "none owned");
            Assert.IsFalse(wallet.Takes(KitItem.Shock), "a third kind");
            Assert.IsFalse(wallet.Take(KitItem.Bottle), "twice");

            Assert.IsTrue(wallet.Leave(KitItem.Bottle));
            Assert.IsTrue(wallet.HasRoom);
            Assert.IsFalse(wallet.Leave(KitItem.Bottle));
            Assert.IsTrue(wallet.Take(KitItem.Bottle));
        }

        [Test]
        public void UsingTheLastOne_FreesItsPlace()
        {
            Wallet wallet = Load("cash:0,bottle:2,take:bottle");
            Assert.IsTrue(wallet.Use(KitItem.Bottle));
            Assert.IsTrue(wallet.Takes(KitItem.Bottle));
            Assert.IsTrue(wallet.Use(KitItem.Bottle));
            Assert.IsFalse(wallet.Takes(KitItem.Bottle));
            Assert.IsFalse(wallet.Use(KitItem.Bottle), "none left");
        }

        [Test]
        public void Save_HasNoSectionSeparator_AndFitsItsPlace()
        {
            string saved = Load("cash:999,bottle:5,smoke:5,jammer:5,shock:5,knife:5,gun:5,take:bottle.shock").Save();
            StringAssert.DoesNotContain("|", saved);
            Assert.Less(saved.Length, 200);
        }
    }
}
