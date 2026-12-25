using System.Reflection;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class StringsTests
    {
        [Test]
        public void EveryKey_HasText()
        {
            int count = 0;
            foreach (FieldInfo field in typeof(Strings.Key).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var key = (string)field.GetRawConstantValue();
                Assert.IsTrue(Strings.TryGet(key, out string value), "missing " + key);
                Assert.IsNotEmpty(value, "empty " + key);
                Assert.AreEqual(value, Strings.Get(key));
                count++;
            }
            Assert.Greater(count, 0);
        }

        [Test]
        public void Get_FormatsTheArgument()
        {
            Assert.AreEqual("Level 3", Strings.Get(Strings.Key.LevelNumber, 3));
        }

        [Test]
        public void TheLaundryHint_BreaksAfterTheFirstSentence()
        {
            Assert.AreEqual("Drag each piece to its basket.\nYou are paid when all 12 are sorted.", Strings.Get(Strings.Key.LaundryHint, 12));
        }

        [Test]
        public void Get_UnknownKey_ReturnsTheKey()
        {
            Assert.AreEqual("no_such_key", Strings.Get("no_such_key"));
        }

        [Test]
        public void ShopTexts_AreWorded()
        {
            Assert.AreEqual("Buy for $1.99", Strings.Get(Strings.Key.BuyFor, "$1.99"));
            Assert.AreEqual("Gold chain is yours!", Strings.Get(Strings.Key.ItemIsYours, Strings.Get(Strings.Key.ItemGoldChain)));
            Assert.AreEqual("Prayer beads are yours!", Strings.Get(Strings.Key.ItemsAreYours, Strings.Get(Strings.Key.ItemPrayerBeads)));
            Assert.AreEqual("Tone 5", Strings.Get(Strings.Key.ItemTone5));
            Assert.AreEqual("Restore purchases", Strings.Get(Strings.Key.RestorePurchases));
        }

        [Test]
        public void RewardTexts_AreWorded()
        {
            Assert.AreEqual("Level 3: escaped!", Strings.Get(Strings.Key.LevelEscaped, 3));
            Assert.AreEqual("Nobody noticed you", new RewardLine(RewardKind.Unseen, 30).Text);
            Assert.AreEqual("Finished with 3 hearts", new RewardLine(RewardKind.Hearts, 20, 3f).Text);
            Assert.AreEqual("Escaped in 30 seconds", new RewardLine(RewardKind.Fast, 15, 30f).Text);
            Assert.AreEqual("Escaped in 7.5 seconds", new RewardLine(RewardKind.Fast, 15, 7.5f).Text);
            Assert.AreEqual("Found the envelope", new RewardLine(RewardKind.Envelope, 25).Text);
            Assert.AreEqual("Stolen from a guard", new RewardLine(RewardKind.Stolen, 20, 1f).Text);
            Assert.AreEqual("Stolen from 2 guards", new RewardLine(RewardKind.Stolen, 20, 2f).Text);
            Assert.AreEqual("+35", MoneyText.Gain(35));
            Assert.AreEqual("+1,200", MoneyText.Gain(1200));
            Assert.AreEqual("Get close behind a guard and you steal 10 to 50", Strings.Get(Strings.Key.HintSteal, 10, 50));
        }
    }
}
