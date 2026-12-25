using System.Collections.Generic;

namespace Hidden.Core
{
    // Every player-visible string; views hold keys, never literals.
    public static class Strings
    {
        // Keys as constants, so a typo fails to compile instead of showing a key to a player.
        public static class Key
        {
            public const string LevelNumber = "level_number";
            public const string Caught = "caught";
            public const string Shot = "shot";
            public const string TryAgain = "try_again";
            public const string Escaped = "escaped";
            public const string PlayAgain = "play_again";
            public const string Shop = "shop";
            public const string TabSkin = "tab_skin";
            public const string TabClothes = "tab_clothes";
            public const string TabCaps = "tab_caps";
            public const string TabExtras = "tab_extras";
            public const string Free = "free";
            public const string Yours = "yours";
            public const string On = "on";
            public const string BuyFor = "buy_for";
            public const string Use = "use";
            public const string TakeOff = "take_off";
            public const string InUse = "in_use";
            public const string OneTimePurchase = "one_time_purchase";
            public const string YouOwnThis = "you_own_this";
            public const string NotAvailableYet = "not_available_yet";
            public const string RestorePurchases = "restore_purchases";
            public const string ItemIsYours = "item_is_yours";
            public const string ItemsAreYours = "items_are_yours";
            public const string PurchasesRestored = "purchases_restored";
            public const string NothingToRestore = "nothing_to_restore";
            public const string StoreUnreachable = "store_unreachable";
            public const string ItemTone1 = "item_skin_tone_1";
            public const string ItemTone2 = "item_skin_tone_2";
            public const string ItemTone3 = "item_skin_tone_3";
            public const string ItemTone4 = "item_skin_tone_4";
            public const string ItemTone5 = "item_skin_tone_5";
            public const string ItemClassic = "item_outfit_classic";
            public const string ItemOldStripes = "item_outfit_stripes";
            public const string ItemFakeGuard = "item_outfit_guard";
            public const string ItemNinja = "item_outfit_ninja";
            public const string ItemGoldenPrisoner = "item_outfit_gold";
            public const string ItemNoCap = "item_cap_none";
            public const string ItemRedCap = "item_cap_red";
            public const string ItemBlackCap = "item_cap_black";
            public const string ItemBeanie = "item_cap_beanie";
            public const string ItemBucketHat = "item_cap_bucket";
            public const string ItemGoldenCap = "item_cap_gold";
            public const string ItemGoldChain = "item_extra_gold_chain";
            public const string ItemGoldBracelet = "item_extra_gold_bracelet";
            public const string ItemPrayerBeads = "item_extra_prayer_beads";
            public const string ItemGoldEarring = "item_extra_gold_earring";
            public const string ItemSunglasses = "item_extra_sunglasses";
        }

        static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            [Key.LevelNumber] = "Level {0}",
            [Key.Caught] = "Caught!",
            [Key.Shot] = "Shot!",
            [Key.TryAgain] = "Try again",
            [Key.Escaped] = "Escaped!",
            [Key.PlayAgain] = "Play again",
            [Key.Shop] = "Shop",
            [Key.TabSkin] = "Skin",
            [Key.TabClothes] = "Clothes",
            [Key.TabCaps] = "Caps",
            [Key.TabExtras] = "Extras",
            [Key.Free] = "Free",
            [Key.Yours] = "Yours",
            [Key.On] = "On",
            [Key.BuyFor] = "Buy for {0}",
            [Key.Use] = "Use",
            [Key.TakeOff] = "Take off",
            [Key.InUse] = "In use",
            [Key.OneTimePurchase] = "One-time purchase",
            [Key.YouOwnThis] = "You own this",
            [Key.NotAvailableYet] = "Not available yet",
            [Key.RestorePurchases] = "Restore purchases",
            [Key.ItemIsYours] = "{0} is yours!",
            [Key.ItemsAreYours] = "{0} are yours!",
            [Key.PurchasesRestored] = "Purchases restored",
            [Key.NothingToRestore] = "Nothing to restore",
            [Key.StoreUnreachable] = "Could not reach the store",
            [Key.ItemTone1] = "Tone 1",
            [Key.ItemTone2] = "Tone 2",
            [Key.ItemTone3] = "Tone 3",
            [Key.ItemTone4] = "Tone 4",
            [Key.ItemTone5] = "Tone 5",
            [Key.ItemClassic] = "Classic orange",
            [Key.ItemOldStripes] = "Old stripes",
            [Key.ItemFakeGuard] = "Fake guard",
            [Key.ItemNinja] = "Ninja",
            [Key.ItemGoldenPrisoner] = "Golden prisoner",
            [Key.ItemNoCap] = "No cap",
            [Key.ItemRedCap] = "Red cap",
            [Key.ItemBlackCap] = "Black cap",
            [Key.ItemBeanie] = "Beanie",
            [Key.ItemBucketHat] = "Bucket hat",
            [Key.ItemGoldenCap] = "Golden cap",
            [Key.ItemGoldChain] = "Gold chain",
            [Key.ItemGoldBracelet] = "Gold bracelet",
            [Key.ItemPrayerBeads] = "Prayer beads",
            [Key.ItemGoldEarring] = "Gold earring",
            [Key.ItemSunglasses] = "Sunglasses",
        };

        public static bool TryGet(string key, out string value) => English.TryGetValue(key, out value);

        // A missing key is a content bug, not a crash: the key itself shows up in a screenshot.
        public static string Get(string key) => TryGet(key, out string value) ? value : key;

        public static string Get(string key, object arg0) => string.Format(Get(key), arg0);
    }
}
