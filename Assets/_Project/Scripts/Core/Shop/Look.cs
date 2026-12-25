using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Core
{
    // What the prisoner wears or is shown wearing: one skin, outfit and cap, and any extras; never changes once made.
    public sealed class Look : IEquatable<Look>
    {
        public static readonly Look Default = new Look(Catalogue.Default(ItemSlot.Skin), Catalogue.Default(ItemSlot.Outfit),
            Catalogue.Default(ItemSlot.Cap), new ItemDef[0]);

        public ItemDef Skin { get; }
        public ItemDef Outfit { get; }
        public ItemDef Cap { get; }
        // In catalogue order, so two looks with the same extras are equal whichever went on first.
        public IReadOnlyList<ItemDef> Extras => extras;

        readonly ItemDef[] extras;

        Look(ItemDef skin, ItemDef outfit, ItemDef cap, ItemDef[] extras)
        {
            Skin = skin;
            Outfit = outfit;
            Cap = cap;
            this.extras = extras;
        }

        // The item of a one-item slot; extras have none.
        public ItemDef In(ItemSlot slot)
        {
            switch (slot)
            {
                case ItemSlot.Skin: return Skin;
                case ItemSlot.Outfit: return Outfit;
                case ItemSlot.Cap: return Cap;
                default: return null;
            }
        }

        public bool Wears(string id) => Skin.Id == id || Outfit.Id == id || Cap.Id == id || Extras.Any(e => e.Id == id);

        public Look With(ItemDef item)
        {
            switch (item.Slot)
            {
                case ItemSlot.Skin: return new Look(item, Outfit, Cap, extras);
                case ItemSlot.Outfit: return new Look(Skin, item, Cap, extras);
                case ItemSlot.Cap: return new Look(Skin, Outfit, item, extras);
                default:
                    if (Extras.Contains(item)) return this;
                    return new Look(Skin, Outfit, Cap, extras.Append(item).OrderBy(IndexInCatalogue).ToArray());
            }
        }

        // A skin is never taken off, and a plain outfit or no cap is what taking one off leaves.
        public Look Without(ItemDef item)
        {
            switch (item.Slot)
            {
                case ItemSlot.Outfit: return Outfit == item ? With(Catalogue.Default(ItemSlot.Outfit)) : this;
                case ItemSlot.Cap: return Cap == item ? With(Catalogue.Default(ItemSlot.Cap)) : this;
                case ItemSlot.Extra:
                    return Extras.Contains(item) ? new Look(Skin, Outfit, Cap, Extras.Where(e => e != item).ToArray()) : this;
                default: return this;
            }
        }

        public bool Equals(Look other) => other != null && Skin == other.Skin && Outfit == other.Outfit && Cap == other.Cap
            && Extras.SequenceEqual(other.Extras);

        public override bool Equals(object obj) => Equals(obj as Look);

        public override int GetHashCode()
        {
            int hash = Skin.Id.GetHashCode() * 31 + Outfit.Id.GetHashCode();
            hash = hash * 31 + Cap.Id.GetHashCode();
            foreach (ItemDef extra in extras) hash = hash * 31 + extra.Id.GetHashCode();
            return hash;
        }

        static int IndexInCatalogue(ItemDef item)
        {
            for (int i = 0; i < Catalogue.Items.Count; i++)
                if (Catalogue.Items[i] == item) return i;
            return int.MaxValue;
        }
    }
}
