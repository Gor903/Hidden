using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class WardrobeTests
    {
        static ItemDef Item(string id)
        {
            Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
            return item;
        }

        static Wardrobe Owning(params string[] ids)
        {
            var wardrobe = new Wardrobe();
            foreach (string id in ids) Assert.IsTrue(wardrobe.Grant(id), id);
            return wardrobe;
        }

        static void AssertDefaults(Wardrobe wardrobe)
        {
            Assert.AreEqual(Look.Default, wardrobe.Worn);
            Assert.AreEqual("skin_tone_1", wardrobe.Worn.Skin.Id);
            Assert.AreEqual("outfit_classic", wardrobe.Worn.Outfit.Id);
            Assert.AreEqual("cap_none", wardrobe.Worn.Cap.Id);
            Assert.IsEmpty(wardrobe.Worn.Extras);
        }

        [Test]
        public void New_WearsTheDefaults_AndOwnsOnlyTheFreeOnes()
        {
            var wardrobe = new Wardrobe();

            AssertDefaults(wardrobe);
            foreach (ItemDef item in Catalogue.Items) Assert.AreEqual(item.Free, wardrobe.Owns(item.Id), item.Id);
        }

        [Test]
        public void Wear_WithoutOwning_IsRefused()
        {
            var wardrobe = new Wardrobe();

            Assert.IsFalse(wardrobe.Wear("outfit_ninja"));
            Assert.IsFalse(wardrobe.Wear("no_such_item"));
            AssertDefaults(wardrobe);
        }

        [Test]
        public void Wear_ReplacesTheSameSlot()
        {
            Wardrobe wardrobe = Owning("cap_red", "cap_gold", "skin_tone_3");

            Assert.IsTrue(wardrobe.Wear("cap_red"));
            Assert.IsTrue(wardrobe.Wear("cap_gold"));
            Assert.IsTrue(wardrobe.Wear("skin_tone_3"));

            Assert.AreEqual("cap_gold", wardrobe.Worn.Cap.Id);
            Assert.AreEqual("skin_tone_3", wardrobe.Worn.Skin.Id);
            Assert.IsFalse(wardrobe.Worn.Wears("cap_red"));
        }

        [Test]
        public void Extras_CombineAndToggle()
        {
            Wardrobe wardrobe = Owning("extra_gold_earring", "extra_gold_chain");

            Assert.IsTrue(wardrobe.Wear("extra_gold_earring"));
            Assert.IsTrue(wardrobe.Wear("extra_gold_chain"));
            CollectionAssert.AreEqual(new[] { "extra_gold_chain", "extra_gold_earring" }, wardrobe.Worn.Extras.Select(e => e.Id), "catalogue order");

            Assert.IsTrue(wardrobe.TakeOff("extra_gold_chain"));
            CollectionAssert.AreEqual(new[] { "extra_gold_earring" }, wardrobe.Worn.Extras.Select(e => e.Id));
            Assert.IsFalse(wardrobe.TakeOff("extra_gold_chain"), "already off");
        }

        [Test]
        public void TakeOff_Outfit_ReturnsClassic()
        {
            Wardrobe wardrobe = Owning("outfit_guard", "cap_red");
            wardrobe.Wear("outfit_guard");
            wardrobe.Wear("cap_red");

            Assert.IsTrue(wardrobe.TakeOff("outfit_guard"));
            Assert.IsTrue(wardrobe.TakeOff("cap_red"));

            AssertDefaults(wardrobe);
        }

        [Test]
        public void TakeOff_Skin_IsRefused()
        {
            Wardrobe wardrobe = Owning("skin_tone_2");
            wardrobe.Wear("skin_tone_2");

            Assert.IsFalse(wardrobe.TakeOff("skin_tone_2"));
            Assert.IsFalse(wardrobe.TakeOff("skin_tone_1"));
            Assert.AreEqual("skin_tone_2", wardrobe.Worn.Skin.Id);
        }

        [Test]
        public void Grant_IsOnce_AndOnlyForKnownPaidItems()
        {
            var wardrobe = new Wardrobe();

            Assert.IsTrue(wardrobe.Grant("cap_red"));
            Assert.IsFalse(wardrobe.Grant("cap_red"), "twice");
            Assert.IsFalse(wardrobe.Grant("cap_none"), "free");
            Assert.IsFalse(wardrobe.Grant("no_such_item"));
            Assert.IsFalse(wardrobe.Grant(null));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("1|cap_red")]
        [TestCase("1|xowned=cap_red|worn=cap_red")]
        [TestCase("1|worn=")]
        [TestCase("1|owned=CAP_RED,cap red|worn=%%%")]
        [TestCase("||||")]
        [TestCase("\0ÿ\n1|owned=")]
        public void Load_Garbage_GivesDefaults(string text)
        {
            Wardrobe wardrobe = Wardrobe.Load(text);

            AssertDefaults(wardrobe);
            Assert.IsFalse(wardrobe.Owns("cap_red"));
        }

        [TestCase("2|owned=outfit_gold|worn=outfit_gold", "outfit_gold", "2|owned=outfit_gold|worn=outfit_gold")]
        [TestCase("1|owned=outfit_gold|worn=outfit_gold|money=5", "outfit_gold", "1|owned=outfit_gold|worn=outfit_gold|money=5")]
        [TestCase("1|owned=outfit_gold|wor", "outfit_classic", "1|owned=outfit_gold|worn=")]
        [TestCase("1|owned=outfit_gold", "outfit_classic", "1|owned=outfit_gold|worn=")]
        [TestCase("1|owned=outfit_gold|worn=outfit_go", "outfit_classic", "1|owned=outfit_gold|worn=")]
        [TestCase("1|money=5|worn=outfit_gold|owned=outfit_gold", "outfit_gold", "1|owned=outfit_gold|worn=outfit_gold|money=5")]
        [TestCase("owned=outfit_gold|worn=outfit_gold", "outfit_gold", "1|owned=outfit_gold|worn=outfit_gold")]
        [TestCase("gar\0bage|owned=outfit_gold|worn=outfit_gold", "outfit_gold", "1|owned=outfit_gold|worn=outfit_gold")]
        [TestCase("0|owned=outfit_gold|worn=outfit_gold", "outfit_gold", "1|owned=outfit_gold|worn=outfit_gold")]
        [TestCase("1|owned=|owned=outfit_gold|worn=|worn=outfit_gold", "outfit_gold", "1|owned=outfit_gold|worn=outfit_gold")]
        public void Load_APartlyReadableSave_KeepsThePurchases(string text, string worn, string saved)
        {
            Wardrobe wardrobe = Wardrobe.Load(text);

            Assert.IsTrue(wardrobe.Owns("outfit_gold"));
            Assert.AreEqual(worn, wardrobe.Worn.Outfit.Id);
            Assert.AreEqual(saved, wardrobe.Save());
            Assert.AreEqual(saved, Wardrobe.Load(saved).Save(), "a second round changes nothing");
        }

        [Test]
        public void Save_KeepsWhatANewerBuildWrote_AfterAPurchaseHere()
        {
            Wardrobe wardrobe = Wardrobe.Load("3|owned=cap_red|worn=cap_red|money=250|jobs=a:1,b:2");

            wardrobe.Grant("cap_gold");
            wardrobe.Wear("cap_gold");

            Assert.AreEqual("3|owned=cap_red,cap_gold|worn=cap_gold|money=250|jobs=a:1,b:2", wardrobe.Save());
        }

        [Test]
        public void Load_ANewerVersion_StillNeverWearsWhatIsNotOwned()
        {
            AssertDefaults(Wardrobe.Load("2|worn=outfit_gold,cap_red|money=5"));
        }

        [Test]
        public void Load_AHostileSave_StaysSmall_AndKeepsTheRealPurchases()
        {
            string strangers = string.Join(",", Enumerable.Range(0, 5000).Select(i => "stranger_" + i));
            string sections = string.Concat(Enumerable.Range(0, 5000).Select(i => "|junk" + i + "=" + i));
            string big = "|money=" + new string('9', 100000);

            string saved = Wardrobe.Load("1|owned=" + strangers + ",cap_red" + big + sections + "|worn=cap_red").Save();

            Assert.Less(saved.Length, 25000);
            Assert.AreEqual(saved, Wardrobe.Load(saved).Save());
            Assert.AreEqual("cap_red", Wardrobe.Load(saved).Worn.Cap.Id, "bought after any number of ids it does not know");
        }

        [Test]
        public void Load_Null_Empty_GiveDefaults()
        {
            AssertDefaults(Wardrobe.Load(null));
            AssertDefaults(Wardrobe.Load(""));
            AssertDefaults(Wardrobe.Load("1|owned=|worn="));
        }

        [Test]
        public void Load_WornButNotOwned_FallsBackToDefault()
        {
            Wardrobe wardrobe = Wardrobe.Load("1|owned=cap_red|worn=cap_gold,outfit_ninja,skin_tone_5,extra_gold_chain");

            AssertDefaults(wardrobe);
            Assert.IsFalse(wardrobe.Owns("cap_gold"));
        }

        [Test]
        public void Load_UnknownOwnedId_IsKeptOnSave_ButNeverWorn()
        {
            Wardrobe wardrobe = Wardrobe.Load("1|owned=cap_red,cape_from_the_future|worn=cape_from_the_future,cap_red");

            Assert.AreEqual("cap_red", wardrobe.Worn.Cap.Id);
            Assert.IsTrue(wardrobe.Owns("cape_from_the_future"));
            Assert.IsFalse(wardrobe.Wear("cape_from_the_future"));
            StringAssert.Contains("cape_from_the_future", wardrobe.Save());
            Assert.IsTrue(Wardrobe.Load(wardrobe.Save()).Owns("cape_from_the_future"));
        }

        [Test]
        public void Load_WrongSlotOrDuplicate_IsIgnored()
        {
            Wardrobe wardrobe = Wardrobe.Load("1|owned=cap_red,cap_red,cap_black,extra_gold_chain|worn=cap_red,cap_black,extra_gold_chain,extra_gold_chain,cap_red");

            Assert.AreEqual("cap_red", wardrobe.Worn.Cap.Id, "the first of a slot wins");
            CollectionAssert.AreEqual(new[] { "extra_gold_chain" }, wardrobe.Worn.Extras.Select(e => e.Id));
            Assert.AreEqual("1|owned=cap_red,cap_black,extra_gold_chain|worn=cap_red,extra_gold_chain", wardrobe.Save());
        }

        [Test]
        public void Load_FreeItemsInOwned_AreNotKept()
        {
            Wardrobe wardrobe = Wardrobe.Load("1|owned=cap_none,skin_tone_1,cap_red|worn=cap_none");

            Assert.AreEqual("1|owned=cap_red|worn=", wardrobe.Save());
        }

        [Test]
        public void Load_TooLongOrOddIds_AreDropped()
        {
            string tooLong = new string('a', 65);
            Wardrobe wardrobe = Wardrobe.Load("1|owned=" + tooLong + ",cap_red|worn=");

            Assert.AreEqual("1|owned=cap_red|worn=", wardrobe.Save());
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            Wardrobe wardrobe = Owning("skin_tone_4", "outfit_gold", "cap_beanie", "extra_gold_chain", "extra_sunglasses", "extra_prayer_beads");
            foreach (string id in new[] { "skin_tone_4", "outfit_gold", "cap_beanie", "extra_gold_chain", "extra_sunglasses" }) wardrobe.Wear(id);

            string text = wardrobe.Save();
            Wardrobe back = Wardrobe.Load(text);

            Assert.AreEqual(wardrobe.Worn, back.Worn);
            foreach (ItemDef item in Catalogue.Items) Assert.AreEqual(wardrobe.Owns(item.Id), back.Owns(item.Id), item.Id);
            Assert.AreEqual(text, back.Save());
        }

        [Test]
        public void Save_StartsWithTheFormatVersion_AndStaysAscii()
        {
            Wardrobe wardrobe = Owning("cap_red");
            wardrobe.Wear("cap_red");

            Assert.AreEqual("1|owned=cap_red|worn=cap_red", wardrobe.Save());
            Assert.AreEqual("1|owned=|worn=", new Wardrobe().Save());
        }

        [Test]
        public void Look_IsAValue_WithOrderedExtras()
        {
            ItemDef chain = Item("extra_gold_chain");
            ItemDef shades = Item("extra_sunglasses");

            Look a = Look.Default.With(shades).With(chain);
            Look b = Look.Default.With(chain).With(shades);

            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreNotEqual(Look.Default, a);
            Assert.IsFalse(Look.Default.Equals(null));
            CollectionAssert.AreEqual(new[] { chain, shades }, a.Extras);
            Assert.IsEmpty(Look.Default.Extras, "With does not touch the original");
        }

        [Test]
        public void Look_WithAndWithout_KeepTheSlotsApart()
        {
            Look look = Look.Default.With(Item("cap_red")).With(Item("outfit_ninja")).With(Item("skin_tone_2"));

            Assert.IsTrue(look.Wears("cap_red"));
            Assert.IsTrue(look.Wears("outfit_ninja"));
            Assert.IsFalse(look.Wears("cap_none"));
            Assert.AreEqual(Look.Default.With(Item("skin_tone_2")), look.Without(Item("cap_red")).Without(Item("outfit_ninja")));
            Assert.AreEqual(look, look.Without(Item("skin_tone_2")), "a skin is never taken off");
            Assert.AreEqual(look, look.Without(Item("cap_black")), "not worn");
            Assert.AreEqual(look, look.With(Item("cap_red")));
        }
    }
}
