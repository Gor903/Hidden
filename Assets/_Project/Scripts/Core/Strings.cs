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
        }

        static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            [Key.LevelNumber] = "Level {0}",
            [Key.Caught] = "Caught!",
            [Key.Shot] = "Shot!",
            [Key.TryAgain] = "Try again",
            [Key.Escaped] = "Escaped!",
            [Key.PlayAgain] = "Play again",
        };

        public static bool TryGet(string key, out string value) => English.TryGetValue(key, out value);

        // A missing key is a content bug, not a crash: the key itself shows up in a screenshot.
        public static string Get(string key) => TryGet(key, out string value) ? value : key;

        public static string Get(string key, object arg0) => string.Format(Get(key), arg0);
    }
}
