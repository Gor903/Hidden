using System.Collections.Generic;

namespace Hidden.Core
{
    // Every thing a prisoner can ask for.
    public static class ThingCatalogue
    {
        static readonly ThingDef[] Defs =
        {
            new ThingDef("radio", Strings.Key.ThingRadio),
            new ThingDef("letter", Strings.Key.ThingLetter),
            new ThingDef("book", Strings.Key.ThingBook),
        };

        public static IReadOnlyList<ThingDef> All => Defs;

        public static bool TryGet(string id, out ThingDef def)
        {
            foreach (ThingDef d in Defs)
            {
                if (d.Id != id) continue;
                def = d;
                return true;
            }
            def = null;
            return false;
        }

        public static string Name(string id) => TryGet(id, out ThingDef def) ? Strings.Get(def.NameKey) : id;
    }
}
