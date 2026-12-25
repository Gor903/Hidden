using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // What the player carries through one run; it is packed once, so a lost life brings nothing back.
    public sealed class Kit
    {
        readonly PlayerSave save;
        readonly List<KitItem> items = new List<KitItem>();
        readonly List<int> left = new List<int>();

        public EconomyDef Economy => save?.Economy;
        public int Count => items.Count;

        // With no save it stays empty.
        public Kit(PlayerSave save = null)
        {
            this.save = save;
            if (save == null) return;
            // Thrown ones first: their button is the one with room to drag either way.
            Pack(thrown: true);
            Pack(thrown: false);
        }

        void Pack(bool thrown)
        {
            foreach (KitItemDef def in KitCatalogue.All)
            {
                if (def.Thrown != thrown || !save.Takes(def.Item)) continue;
                items.Add(def.Item);
                left.Add(Math.Min(save.Owned(def.Item), save.Economy.eachPerLevel));
            }
        }

        public KitItem ItemIn(int slot) => items[slot];

        public int Left(int slot) => slot >= 0 && slot < left.Count ? left[slot] : 0;

        public bool Has(int slot, KitItem item) => Left(slot) > 0 && items[slot] == item;

        // Gone from the save at once, so closing the game does not bring it back.
        public bool Use(int slot)
        {
            if (Left(slot) <= 0 || !save.Use(items[slot])) return false;
            left[slot]--;
            return true;
        }
    }
}
