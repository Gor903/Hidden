using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    // The editor menu's approval of a purchase that waited, with the game shut.
    public class ShopToolsTests
    {
        static readonly ProductDef[] Packs = { new ProductDef("money_small", ProductKind.Repeatable, "$0.99") };

        bool hadMemory;
        string memory;

        [SetUp]
        public void Save()
        {
            hadMemory = PlayerPrefs.HasKey(EditorStore.Key);
            memory = PlayerPrefs.GetString(EditorStore.Key);
            PlayerPrefs.DeleteKey(EditorStore.Key);
        }

        [TearDown]
        public void Restore()
        {
            if (hadMemory) PlayerPrefs.SetString(EditorStore.Key, memory);
            else PlayerPrefs.DeleteKey(EditorStore.Key);
        }

        static void Wait()
        {
            var store = new EditorPurchaseService(true, new PrefsWardrobeStore(EditorStore.Key), () => StoreAnswer.Waits);
            store.Init(Packs);
            store.Buy("money_small");
            StringAssert.StartsWith("wait:money_small:", PlayerPrefs.GetString(EditorStore.Key));
        }

        [Test]
        public void Approving_WithTheGameShut_LeavesAPaidPurchaseForTheNextStart()
        {
            Wait();

            ShopTools.ApproveWaiting();

            StringAssert.StartsWith("paid:money_small:", PlayerPrefs.GetString(EditorStore.Key));
        }

        [Test]
        public void Declining_WithTheGameShut_RemovesIt()
        {
            Wait();

            ShopTools.DeclineWaiting();

            Assert.AreEqual("", PlayerPrefs.GetString(EditorStore.Key));
        }
    }
}
