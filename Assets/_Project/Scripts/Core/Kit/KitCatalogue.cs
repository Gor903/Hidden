using System.Collections.Generic;

namespace Hidden.Core
{
    // Every escape item, indexed by its kind.
    public static class KitCatalogue
    {
        static readonly KitItemDef[] Defs =
        {
            new KitItemDef(KitItem.Bottle, "bottle", Strings.Key.KitBottle, Strings.Key.KitBottleInfo, thrown: true, ready: true),
            new KitItemDef(KitItem.Smoke, "smoke", Strings.Key.KitSmoke, Strings.Key.KitSmokeInfo, thrown: true, ready: false),
            new KitItemDef(KitItem.Jammer, "jammer", Strings.Key.KitJammer, Strings.Key.KitJammerInfo, thrown: false, ready: false),
            new KitItemDef(KitItem.Shock, "shock", Strings.Key.KitShock, Strings.Key.KitShockInfo, thrown: false, ready: true),
            new KitItemDef(KitItem.Knife, "knife", Strings.Key.KitKnife, Strings.Key.KitKnifeInfo, thrown: false, ready: false),
            new KitItemDef(KitItem.Gun, "gun", Strings.Key.KitGun, Strings.Key.KitGunInfo, thrown: false, ready: false),
        };

        public static IReadOnlyList<KitItemDef> All => Defs;

        public static KitItemDef Of(KitItem item) => Defs[(int)item];

        public static bool TryGet(string id, out KitItemDef def)
        {
            foreach (KitItemDef d in Defs)
            {
                if (d.Id != id) continue;
                def = d;
                return true;
            }
            def = null;
            return false;
        }
    }
}
