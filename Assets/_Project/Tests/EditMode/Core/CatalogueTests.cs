using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class CatalogueTests
    {
        // The paid rows of the publishing sheet, which the store listing is made from.
        static readonly (string Id, string Price)[] Paid =
        {
            ("skin_tone_2", "$1.99"), ("skin_tone_3", "$1.99"), ("skin_tone_4", "$1.99"), ("skin_tone_5", "$1.99"),
            ("outfit_stripes", "$1.99"), ("outfit_guard", "$2.99"), ("outfit_ninja", "$3.99"), ("outfit_gold", "$4.99"),
            ("cap_red", "$0.99"), ("cap_black", "$0.99"), ("cap_beanie", "$0.99"), ("cap_bucket", "$0.99"), ("cap_gold", "$1.99"),
            ("extra_gold_chain", "$1.99"), ("extra_gold_bracelet", "$0.99"), ("extra_prayer_beads", "$0.99"),
            ("extra_gold_earring", "$0.99"), ("extra_sunglasses", "$0.99"),
        };

        [Test]
        public void Ids_AreUnique()
        {
            CollectionAssert.AllItemsAreUnique(Catalogue.Items.Select(i => i.Id));
        }

        [Test]
        public void PaidItems_MatchThePublishingSheet()
        {
            var paid = Catalogue.Items.Where(i => !i.Free).Select(i => (i.Id, i.EditorPrice)).ToArray();

            CollectionAssert.AreEquivalent(Paid, paid);
            CollectionAssert.AreEquivalent(Paid, Catalogue.Products.Select(p => (p.Id, p.EditorPrice)));
        }

        [Test]
        public void EveryItem_IsAOneTimeProduct()
        {
            Assert.AreEqual(18, Catalogue.Products.Count);
            Assert.IsTrue(Catalogue.Products.All(p => p.Kind == ProductKind.OneTime));
        }

        [Test]
        public void ProductId_IsTheItemId_OnlyWhenPaid()
        {
            foreach (ItemDef item in Catalogue.Items)
                Assert.AreEqual(item.Free ? null : item.Id, item.ProductId, item.Id);
        }

        [Test]
        public void EachSlot_HasOneFreeDefault_ExceptExtras()
        {
            foreach (ItemSlot slot in new[] { ItemSlot.Skin, ItemSlot.Outfit, ItemSlot.Cap })
            {
                Assert.AreEqual(1, Catalogue.InSlot(slot).Count(i => i.Free), slot.ToString());
                Assert.IsTrue(Catalogue.Default(slot).Free, slot.ToString());
            }
            Assert.AreEqual("skin_tone_1", Catalogue.Default(ItemSlot.Skin).Id);
            Assert.AreEqual("outfit_classic", Catalogue.Default(ItemSlot.Outfit).Id);
            Assert.AreEqual("cap_none", Catalogue.Default(ItemSlot.Cap).Id);
            Assert.IsNull(Catalogue.Default(ItemSlot.Extra));
            Assert.IsFalse(Catalogue.InSlot(ItemSlot.Extra).Any(i => i.Free));
        }

        [Test]
        public void AllPaidTones_ShareOnePrice()
        {
            var prices = Catalogue.InSlot(ItemSlot.Skin).Where(i => !i.Free).Select(i => i.EditorPrice).Distinct().ToArray();

            Assert.AreEqual(1, prices.Length);
            Assert.AreEqual(4, Catalogue.InSlot(ItemSlot.Skin).Count(i => !i.Free));
        }

        [Test]
        public void SlotSizes_MatchTheShopTabs()
        {
            Assert.AreEqual(5, Catalogue.InSlot(ItemSlot.Skin).Count());
            Assert.AreEqual(5, Catalogue.InSlot(ItemSlot.Outfit).Count());
            Assert.AreEqual(6, Catalogue.InSlot(ItemSlot.Cap).Count());
            Assert.AreEqual(5, Catalogue.InSlot(ItemSlot.Extra).Count());
            Assert.IsEmpty(Catalogue.InSlot(null));
        }

        [Test]
        public void EveryNameKey_HasText()
        {
            foreach (ItemDef item in Catalogue.Items)
                Assert.IsTrue(Strings.TryGet(item.NameKey, out string text) && text.Length > 0, item.Id);
        }

        [Test]
        public void OnlyThePluralNames_AreMarkedPlural()
        {
            CollectionAssert.AreEquivalent(new[] { "outfit_stripes", "extra_prayer_beads", "extra_sunglasses" },
                Catalogue.Items.Where(i => i.Plural).Select(i => i.Id));
        }

        [Test]
        public void TryGet_FindsKnownIds_AndRefusesTheRest()
        {
            Assert.IsTrue(Catalogue.TryGet("cap_red", out ItemDef red));
            Assert.AreEqual(ItemSlot.Cap, red.Slot);
            Assert.IsFalse(Catalogue.TryGet("no_such_item", out ItemDef none));
            Assert.IsNull(none);
            Assert.IsFalse(Catalogue.TryGet(null, out _));
        }
    }
}
