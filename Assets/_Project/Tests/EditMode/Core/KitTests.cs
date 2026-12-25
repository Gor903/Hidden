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
        public void WithoutASave_ItIsEmpty()
        {
            var kit = new Kit();
            Assert.AreEqual(0, kit.Count);
            Assert.AreEqual(0, kit.Left(0));
            Assert.IsFalse(kit.Use(0));
            Assert.IsFalse(kit.Has(0, KitItem.Bottle));
        }

        [Test]
        public void TheCatalogue_IsIndexedByKind_WithTwoReady()
        {
            for (int i = 0; i < KitCatalogue.All.Count; i++) Assert.AreEqual((KitItem)i, KitCatalogue.All[i].Item);
            Assert.AreEqual(Enum.GetValues(typeof(KitItem)).Length, KitCatalogue.All.Count);
            foreach (KitItemDef def in KitCatalogue.All)
                Assert.AreEqual(def.Item == KitItem.Bottle || def.Item == KitItem.Shock, def.Ready, def.Id);
        }
    }
}
