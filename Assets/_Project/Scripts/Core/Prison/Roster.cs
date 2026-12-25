using System.Collections.Generic;

namespace Hidden.Core
{
    // Who lives in each cell, in the order of PrisonMap's rooms; the first is the player.
    public static class Roster
    {
        static readonly string[] Keys =
        {
            Strings.Key.PrisonYou, Strings.Key.PrisonNico, Strings.Key.PrisonTom, Strings.Key.PrisonSlick, Strings.Key.PrisonDoc,
            Strings.Key.PrisonSam, Strings.Key.PrisonRed, Strings.Key.PrisonRookie, Strings.Key.PrisonChef, Strings.Key.PrisonEd,
        };

        public static IReadOnlyList<string> NameKeys => Keys;
    }
}
