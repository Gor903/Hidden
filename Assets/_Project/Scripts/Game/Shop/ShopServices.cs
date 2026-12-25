using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Picks the save and the store behind the shop; only the editor ever gets the fake store or a test's own.
    public sealed class ShopServices
    {
        // Apart, because a Linux player built here shares the editor's PlayerPrefs, and a fake purchase must not reach it.
        public const string PlayerSaveKey = "wardrobe";
        public const string EditorSaveKey = "wardrobe_editor";

        public readonly IWardrobeStore Store;
        public readonly IPurchaseService Purchases;

        public ShopServices(IWardrobeStore store, IPurchaseService purchases)
        {
            Store = store;
            Purchases = purchases;
        }

#if UNITY_EDITOR
        // Tests set this before the game boots; it is not compiled into a player.
        public static Func<ShopServices> Override;

        // Out of play mode nothing is read or saved, so tests and captures never meet the look saved in the editor.
        public static ShopServices Create()
        {
            if (Override != null) return Override();
            IWardrobeStore store = Application.isPlaying ? new PrefsWardrobeStore(EditorSaveKey) : (IWardrobeStore)new MemoryWardrobeStore();
            return new ShopServices(store, new EditorPurchaseService());
        }
#else
        public static ShopServices Create() => new ShopServices(new PrefsWardrobeStore(PlayerSaveKey), new NullPurchaseService());
#endif
    }
}
