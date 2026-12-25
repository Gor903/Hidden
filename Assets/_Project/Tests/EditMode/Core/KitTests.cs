using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class KitTests
    {
        static PlayerSave Save(string money, out MemoryWardrobeStore store)
        {
            store = new MemoryWardrobeStore { Text = "1|money=" + money };
            return new PlayerSave(store, TestEconomy.Def());
        }

        [Test]
        public void ItPacksThePickedKinds_ThrownFirst_UpToTheLimit()
        {
            var kit = new Kit(Save("cash:0,bottle:5,shock:1,take:shock.bottle", out _));

            Assert.AreEqual(2, kit.Count);
            Assert.AreEqual(KitItem.Bottle, kit.ItemIn(0));
            Assert.AreEqual(2, kit.Left(0), "five owned, two may come along");
            Assert.AreEqual(KitItem.Shock, kit.ItemIn(1));
            Assert.AreEqual(1, kit.Left(1));
        }

        [Test]
        public void Use_IsSavedAtOnce_AndStopsAtTheCarriedOnes()
        {
            PlayerSave save = Save("cash:0,bottle:3,take:bottle", out MemoryWardrobeStore store);
            var kit = new Kit(save);

            Assert.IsTrue(kit.Use(0));
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("bottle:2", store.Text);
            Assert.IsTrue(kit.Use(0));
            Assert.IsFalse(kit.Use(0), "the third one stayed at home");
            Assert.AreEqual(1, save.Owned(KitItem.Bottle));
            Assert.AreEqual(1, new Kit(save).Left(0), "and comes along next time");
        }

        [Test]
        public void ItPacksAnyTwoKinds()
        {
            var tapped = new Kit(Save("cash:0,knife:1,gun:4,take:gun.knife", out _));
            Assert.AreEqual(KitItem.Knife, tapped.ItemIn(0), "in the order of the kit screen");
            Assert.AreEqual(KitItem.Gun, tapped.ItemIn(1));
            Assert.AreEqual(2, tapped.Left(1));
            var mixed = new Kit(Save("cash:0,jammer:1,smoke:1,take:jammer.smoke", out _));
            Assert.AreEqual(KitItem.Smoke, mixed.ItemIn(0), "the thrown one first");
        }

        [Test]
        public void WithoutASave_ItIsEmpty()
        {
            var kit = new Kit();
            Assert.AreEqual(0, kit.Count);
            Assert.AreEqual(0, kit.Left(0));
            Assert.IsFalse(kit.Use(0));
            Assert.IsFalse(kit.Has(0, KitItem.Bottle));
        }

        [Test]
        public void TheCatalogue_IsIndexedByKind_WithOnlyTheThrownOnesAimed()
        {
            for (int i = 0; i < KitCatalogue.All.Count; i++) Assert.AreEqual((KitItem)i, KitCatalogue.All[i].Item);
            Assert.AreEqual(Enum.GetValues(typeof(KitItem)).Length, KitCatalogue.All.Count);
            foreach (KitItemDef def in KitCatalogue.All)
                Assert.AreEqual(def.Item == KitItem.Bottle || def.Item == KitItem.Smoke, def.Thrown, def.Id);
        }
    }
}
