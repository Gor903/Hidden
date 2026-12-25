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
    }
}
