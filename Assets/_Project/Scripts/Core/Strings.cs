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
            public const string EscapeKit = "escape_kit";
            public const string KitTitle = "kit_title";
            public const string KitSub = "kit_sub";
            public const string YouHave = "you_have";
            public const string InPockets = "in_pockets";
            public const string BuyForMoney = "buy_for_money";
            public const string TakeAlong = "take_along";
            public const string LeaveBehind = "leave_behind";
            public const string KindsFull = "kinds_full";
            public const string HaveMost = "have_most";
            public const string KitBottle = "kit_bottle";
            public const string KitSmoke = "kit_smoke";
            public const string KitJammer = "kit_jammer";
            public const string KitShock = "kit_shock";
            public const string KitKnife = "kit_knife";
            public const string KitGun = "kit_gun";
            public const string KitBottleInfo = "kit_bottle_info";
            public const string KitSmokeInfo = "kit_smoke_info";
            public const string KitJammerInfo = "kit_jammer_info";
            public const string KitShockInfo = "kit_shock_info";
            public const string KitKnifeInfo = "kit_knife_info";
            public const string KitGunInfo = "kit_gun_info";
            public const string ChipFar = "chip_far";
            public const string ChipClose = "chip_close";
            public const string ChipShort = "chip_short";
            public const string ChipLevel = "chip_level";
            public const string ChipBehind = "chip_behind";
            public const string ChipLine = "chip_line";
            public const string ChipQuiet = "chip_quiet";
            public const string ChipLoud = "chip_loud";
            public const string ChipSeconds = "chip_seconds";
            public const string Crash = "crash";
            public const string HintThrow = "hint_throw";
            public const string HintLetGo = "hint_let_go";
            public const string HintCancel = "hint_cancel";
            public const string HintShock = "hint_shock";
            public const string HintKnife = "hint_knife";
            public const string HintGun = "hint_gun";
            public const string HintNoCamera = "hint_no_camera";
            public const string HintJammed = "hint_jammed";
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
            [Key.EscapeKit] = "Escape kit",
            [Key.KitTitle] = "Buy with game money",
            [Key.KitSub] = "Each one is used once. Take up to {0} kinds into a level.",
            [Key.YouHave] = "You have {0}",
            [Key.InPockets] = "Taking {0}",
            [Key.BuyForMoney] = "Buy for",
            [Key.TakeAlong] = "Take into the level",
            [Key.LeaveBehind] = "Leave behind",
            [Key.KindsFull] = "Only {0} kinds fit",
            [Key.HaveMost] = "You cannot carry more",
            [Key.KitBottle] = "Glass bottle",
            [Key.KitSmoke] = "Smoke can",
            [Key.KitJammer] = "Camera jammer",
            [Key.KitShock] = "Electroshock",
            [Key.KitKnife] = "Knife",
            [Key.KitGun] = "Gun",
            [Key.KitBottleInfo] = "Breaks where it lands. Guards who hear it walk there to look.",
            [Key.KitSmokeInfo] = "A cloud that no guard or camera sees through for {0} seconds.",
            [Key.KitJammerInfo] = "Switches off every camera in the level for {0} seconds.",
            [Key.KitShockInfo] = "Freezes one guard for {0} seconds, even while he is aiming at you. It makes no noise.",
            [Key.KitKnifeInfo] = "Held to a guard's back: he puts his hands up and stands still for {0} seconds.",
            [Key.KitGunInfo] = "One bullet. The guard stays down until the level ends, but every other guard comes to look.",
            [Key.ChipFar] = "Long throw",
            [Key.ChipClose] = "Close range",
            [Key.ChipShort] = "Short throw",
            [Key.ChipLevel] = "Whole level",
            [Key.ChipBehind] = "From behind",
            [Key.ChipLine] = "Clear line",
            [Key.ChipQuiet] = "Quiet",
            [Key.ChipLoud] = "Loud",
            [Key.ChipSeconds] = "{0} seconds",
            [Key.Crash] = "Crash!",
            [Key.HintThrow] = "Hold the button, drag to aim, let go to throw",
            [Key.HintLetGo] = "Let go to throw, or drag back to the button",
            [Key.HintCancel] = "Let go here to keep it",
            [Key.HintShock] = "Works up close, with a clear line to a guard",
            [Key.HintKnife] = "Quiet, but you must reach his back unseen",
            [Key.HintGun] = "Needs a clear line to a guard",
            [Key.HintNoCamera] = "There is no camera here",
            [Key.HintJammed] = "The cameras are already off",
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
