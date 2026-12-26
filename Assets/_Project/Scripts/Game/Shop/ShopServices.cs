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
            // Out of play mode nothing is kept, like the wardrobe.
            IPurchaseService purchases = Application.isPlaying
                ? new EditorPurchaseService(true, new PrefsWardrobeStore(EditorStore.Key), () => EditorStore.Answer)
                : new EditorPurchaseService();
            return new ShopServices(store, purchases, Application.isPlaying ? (IDaySource)new EditorDays() : new UnknownDay());
        }
#else
        public static ShopServices Create() => new ShopServices(new PrefsWardrobeStore(PlayerSaveKey), new NullPurchaseService(), PlayerDays());

#if UNITY_ANDROID
        static IDaySource PlayerDays() => new TrustedDays(new PlayTrustedClock(), () => Time.realtimeSinceStartupAsDouble);
#else
        // A desktop build has nobody to ask, and the computer's own clock is not trusted.
        static IDaySource PlayerDays() => new UnknownDay();
#endif
#endif
    }

#if UNITY_EDITOR
    // The fake store's unfinished purchases and its next answer, in the editor's prefs so a menu can set them while the game runs.
    public static class EditorStore
    {
        public const string Key = "editor_store";
        public const string AnswerKey = "editor_store_answer";

        public static StoreAnswer Answer
        {
            get
            {
                int saved = PlayerPrefs.GetInt(AnswerKey, (int)StoreAnswer.Pays);
                return Enum.IsDefined(typeof(StoreAnswer), saved) ? (StoreAnswer)saved : StoreAnswer.Pays;
            }
            set
            {
                PlayerPrefs.SetInt(AnswerKey, (int)value);
                PlayerPrefs.Save();
            }
        }
    }

    // The editor's own day, moved by hand from a menu so daily things can be tried; no clock is read.
    public sealed class EditorDays : IDaySource
    {
        public const string Key = "editor_day";
        public const string OfflineKey = "editor_no_internet";
        const int FirstDay = 1;

        // Stands in for a phone that has had no internet since it started.
        public static bool Offline
        {
            get => PlayerPrefs.GetInt(OfflineKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(OfflineKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public int? Today => Offline ? (int?)null : PlayerPrefs.GetInt(Key, FirstDay);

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
