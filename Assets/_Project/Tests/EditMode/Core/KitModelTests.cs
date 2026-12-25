using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class KitModelTests
    {
        MemoryWardrobeStore store;

        KitModel Model(string money)
        {
            store = new MemoryWardrobeStore { Text = "1|money=" + money };
            return new KitModel(new PlayerSave(store, TestEconomy.Def()));
        }

        [TestCase("cash:100", KitItem.Bottle, KitButton.Buy)]
        [TestCase("cash:1", KitItem.Bottle, KitButton.TooDear)]
        [TestCase("cash:100,bottle:5", KitItem.Bottle, KitButton.HaveMost)]
        [TestCase("cash:100", KitItem.Smoke, KitButton.Buy)]
        [TestCase("cash:100", KitItem.Jammer, KitButton.Buy)]
        [TestCase("cash:100", KitItem.Knife, KitButton.Buy)]
        [TestCase("cash:100", KitItem.Gun, KitButton.Buy)]
        [TestCase("cash:16", KitItem.Gun, KitButton.TooDear)]
        public void TheButton_FitsTheSelectedItem(string money, KitItem item, KitButton expected)
        {
            KitModel kit = Model(money);
            kit.Tap(item);
            Assert.AreEqual(expected, kit.Button);
            int before = kit.Money;
            int owned = kit.Owned(item);
            kit.Press();
            bool bought = expected == KitButton.Buy;
            Assert.AreEqual(bought ? before - TestEconomy.Def().Price(item) : before, kit.Money);
            Assert.AreEqual(bought ? owned + 1 : owned, kit.Owned(item));
        }

        [Test]
        public void TheChoice_PacksAndUnpacks()
        {
            KitModel kit = Model("cash:0,bottle:4");
            Assert.AreEqual(KitChoice.Take, kit.Choice);
            Assert.AreEqual(0, kit.Taking(KitItem.Bottle));
            kit.PressChoice();
            Assert.AreEqual(KitChoice.Leave, kit.Choice);
            Assert.AreEqual(2, kit.Taking(KitItem.Bottle), "four owned, two may come along");
            Assert.AreEqual(1, store.Saves);
            kit.PressChoice();
            Assert.AreEqual(KitChoice.Take, kit.Choice);

            kit.Tap(KitItem.Shock);
            Assert.AreEqual(KitChoice.Hidden, kit.Choice, "none owned");
            kit.Tap(KitItem.Gun);
            Assert.AreEqual(KitChoice.Hidden, kit.Choice);
        }

        [Test]
        public void TheChoice_SaysWhenTheKitIsFull()
        {
            EconomyDef one = TestEconomy.Def();
            one.kindsPerLevel = 1;
            var kit = new KitModel(new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:0,bottle:1,shock:1,take:bottle" }, one));
            kit.Tap(KitItem.Shock);
            Assert.AreEqual(KitChoice.NoRoom, kit.Choice);
            kit.PressChoice();
            Assert.AreEqual(0, kit.Taking(KitItem.Shock));
        }

        [Test]
        public void TheWords_TakeTheirNumbersFromTheEconomy()
        {
            KitModel kit = Model("cash:0");
            kit.Tap(KitItem.Shock);
            Assert.AreEqual("Freezes one guard for 4 seconds, even while he is aiming at you. It makes no noise.", kit.Info);
            CollectionAssert.AreEqual(new[] { "Close range", "Quiet", "4 seconds" }, kit.Chips);
            kit.Tap(KitItem.Bottle);
            CollectionAssert.AreEqual(new[] { "Long throw", "Loud" }, kit.Chips);
            kit.Tap(KitItem.Smoke);
            Assert.AreEqual("A cloud that no guard or camera sees through for 3 seconds.", kit.Info);
            CollectionAssert.AreEqual(new[] { "Short throw", "Quiet", "3 seconds" }, kit.Chips);
            kit.Tap(KitItem.Jammer);
            Assert.AreEqual("Switches off every camera in the level for 7 seconds.", kit.Info);
            CollectionAssert.AreEqual(new[] { "Whole level", "Quiet", "7 seconds" }, kit.Chips);
            kit.Tap(KitItem.Knife);
            Assert.AreEqual("Held to a guard's back: he puts his hands up and stands still for 9 seconds.", kit.Info);
            CollectionAssert.AreEqual(new[] { "From behind", "Quiet", "9 seconds" }, kit.Chips);
            kit.Tap(KitItem.Gun);
            Assert.AreEqual("One bullet. The guard stays down until the level ends, but every other guard comes to look.", kit.Info);
            CollectionAssert.AreEqual(new[] { "Clear line", "Loud" }, kit.Chips);
        }

        [Test]
        public void Changed_ComesWithEveryTapAndPurchase()
        {
            KitModel kit = Model("cash:100");
            int changed = 0;
            kit.Changed += () => changed++;
            kit.Tap(KitItem.Shock);
            kit.Press();
            Assert.AreEqual(2, changed);
        }

        [TestCase(0, "0")]
        [TestCase(95, "95")]
        [TestCase(1500, "1,500")]
        [TestCase(9999999, "9,999,999")]
        public void Money_IsWrittenWithCommas(int amount, string text)
        {
            Assert.AreEqual(text, MoneyText.Of(amount));
        }
    }
}
