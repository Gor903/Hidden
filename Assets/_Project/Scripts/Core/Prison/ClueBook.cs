namespace Hidden.Core
{
    // The words of the clues; each speaks only for the one who says it, so no two shown together can contradict each other.
    static class ClueBook
    {
        public static readonly string[] BadSigns = { Strings.Key.ClueLooksAway, Strings.Key.ClueHandsShake, Strings.Key.ClueChangesSubject, Strings.Key.ClueInAHurry };
        public static readonly string[] GoodSigns = { Strings.Key.ClueLooksInEyes, Strings.Key.ClueWritesItDown, Strings.Key.ClueShakesHands, Strings.Key.ClueCalm };
        public static readonly string[] BadWords = { Strings.Key.ClueStillOwes, Strings.Key.ClueHides, Strings.Key.ClueForgot, Strings.Key.ClueWaited };
        public static readonly string[] GoodWords = { Strings.Key.CluePaidMe, Strings.Key.CluePaidEarly, Strings.Key.CluePaidAll, Strings.Key.ClueReturnedBook };
    }
}
