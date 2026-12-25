using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // What the player owns and wears, and its save text; a damaged or edited save can never put on something not owned.
    public sealed class Wardrobe
    {
        const string Version = "1";
        const string OwnedPrefix = "owned=";
        const string WornPrefix = "worn=";
        const char PartSeparator = '|';
        const char ItemSeparator = ',';
        const int MaxIdLength = 64;
        // A real save holds at most the catalogue; the rest is a damaged or hostile text.
        const int MaxOwned = 256;

        // Paid items only, in the order they were got; ids this build does not know stay so a newer save is not lost.
        readonly List<string> owned = new List<string>();

        public Look Worn { get; private set; } = Look.Default;

        public bool Owns(string id)
        {
            if (id == null) return false;
            if (Catalogue.TryGet(id, out ItemDef item) && item.Free) return true;
            return owned.Contains(id);
        }

        // True when the item is new to the wardrobe.
        public bool Grant(string id)
        {
            if (!Catalogue.TryGet(id, out ItemDef item) || item.Free || owned.Contains(id)) return false;
            owned.Add(id);
            return true;
        }

        public bool Wear(string id)
        {
            if (!Catalogue.TryGet(id, out ItemDef item) || !Owns(id)) return false;
            Worn = Worn.With(item);
            return true;
        }

        // False when nothing changed: a skin cannot come off, and a plain outfit or no cap is already what is left.
        public bool TakeOff(string id)
        {
            if (!Catalogue.TryGet(id, out ItemDef item)) return false;
            Look next = Worn.Without(item);
            if (next.Equals(Worn)) return false;
            Worn = next;
            return true;
        }

        public string Save()
        {
            var worn = new List<string>();
            AddPaid(worn, Worn.Skin);
            AddPaid(worn, Worn.Outfit);
            AddPaid(worn, Worn.Cap);
            foreach (ItemDef extra in Worn.Extras) AddPaid(worn, extra);
            return Version + PartSeparator + OwnedPrefix + string.Join(ItemSeparator.ToString(), owned)
                + PartSeparator + WornPrefix + string.Join(ItemSeparator.ToString(), worn);
        }

        // Never throws: anything it cannot read gives the free defaults.
        public static Wardrobe Load(string text)
        {
            var wardrobe = new Wardrobe();
            if (string.IsNullOrEmpty(text)) return wardrobe;
            string[] parts = text.Split(PartSeparator);
            if (parts.Length != 3 || parts[0] != Version || !parts[1].StartsWith(OwnedPrefix, StringComparison.Ordinal)
                || !parts[2].StartsWith(WornPrefix, StringComparison.Ordinal)) return wardrobe;

            foreach (string id in parts[1].Substring(OwnedPrefix.Length).Split(ItemSeparator))
            {
                if (wardrobe.owned.Count >= MaxOwned) break;
                bool free = Catalogue.TryGet(id, out ItemDef item) && item.Free;
                if (IsValidId(id) && !free && !wardrobe.owned.Contains(id)) wardrobe.owned.Add(id);
            }

            var taken = new HashSet<ItemSlot>();
            foreach (string id in parts[2].Substring(WornPrefix.Length).Split(ItemSeparator))
            {
                if (!Catalogue.TryGet(id, out ItemDef item) || !wardrobe.Owns(id)) continue;
                if (item.Slot != ItemSlot.Extra && !taken.Add(item.Slot)) continue;
                wardrobe.Worn = wardrobe.Worn.With(item);
            }
            return wardrobe;
        }

        static void AddPaid(List<string> into, ItemDef item)
        {
            if (!item.Free) into.Add(item.Id);
        }

        static bool IsValidId(string id)
        {
            if (id.Length == 0 || id.Length > MaxIdLength) return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_')) return false;
            return true;
        }
    }
}
