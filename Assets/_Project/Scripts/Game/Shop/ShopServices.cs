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
        public readonly IDaySource Days;

        public ShopServices(IWardrobeStore store, IPurchaseService purchases, IDaySource days = null)
        {
            Store = store;
            Purchases = purchases;
            Days = days ?? new UnknownDay();
        }

#if UNITY_EDITOR
        // Tests set this before the game boots; it is not compiled into a player.
        public static Func<ShopServices> Override;

        // Out of play mode nothing is read or saved, so tests and captures never meet the look saved in the editor.
        public static ShopServices Create()
        {
            if (Override != null) return Override();
            IWardrobeStore store = Application.isPlaying ? new PrefsWardrobeStore(EditorSaveKey) : (IWardrobeStore)new MemoryWardrobeStore();
            return new ShopServices(store, new EditorPurchaseService(), Application.isPlaying ? (IDaySource)new EditorDays() : new UnknownDay());
        }
#else
        // No clock is trusted yet, so a phone never starts a day over.
        public static ShopServices Create() => new ShopServices(new PrefsWardrobeStore(PlayerSaveKey), new NullPurchaseService(), new UnknownDay());
#endif
    }

#if UNITY_EDITOR
    // The editor's own day, moved by hand from a menu so the daily job counts can be tried; the phone's clock is never read.
    public sealed class EditorDays : IDaySource
    {
        public const string Key = "editor_day";
        const int FirstDay = 1;

        public int? Today => PlayerPrefs.GetInt(Key, FirstDay);

        public static int Next()
        {
            int day = PlayerPrefs.GetInt(Key, FirstDay) + 1;
            PlayerPrefs.SetInt(Key, day);
            PlayerPrefs.Save();
            return day;
        }
    }
#endif
}
