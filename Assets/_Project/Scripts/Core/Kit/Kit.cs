using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // What the player carries through one run; a lost life brings back only what the level cannot be won without.
    public sealed class Kit
    {
        sealed class Slot
        {
            public KitItem Item;
            public int Left;
            // What a new life starts with again; zero for his own choice.
            public int Needed;
            // Taken out of the save so far in this run.
            public int Paid;
        }

        readonly PlayerSave save;
        readonly List<Slot> slots = new List<Slot>();

        public EconomyDef Economy => save?.Economy;
        public int Count => slots.Count;

        // With no save it stays empty; needed items come along without being picked and leave his own picks as they are.
        public Kit(PlayerSave save = null, IReadOnlyList<NeedDef> needs = null)
        {
            this.save = save;
            if (save == null) return;
            var needed = new int[KitCatalogue.All.Count];
            int room = save.Economy.kindsPerLevel;
            for (int i = 0; needs != null && i < needs.Count; i++)
            {
                needed[(int)needs[i].Item] = needs[i].count;
                room--;
            }
            var packed = new List<KitItemDef>();
            foreach (KitItemDef def in KitCatalogue.All)
            {
                bool own = needed[(int)def.Item] == 0;
                if (own && (room <= 0 || !save.Takes(def.Item))) continue;
                if (own) room--;
                packed.Add(def);
            }
            // Thrown ones first: their button is the one with room to drag either way.
            Pack(packed, needed, thrown: true);
            Pack(packed, needed, thrown: false);
        }

        void Pack(List<KitItemDef> packed, int[] needed, bool thrown)
        {
            foreach (KitItemDef def in packed)
            {
                if (def.Thrown != thrown) continue;
                int must = Math.Min(needed[(int)def.Item], save.Owned(def.Item));
                slots.Add(new Slot { Item = def.Item, Needed = must, Left = needed[(int)def.Item] > 0 ? must : Math.Min(save.Owned(def.Item), save.Economy.eachPerLevel) });
            }
        }

        public KitItem ItemIn(int slot) => slots[slot].Item;

        public int Left(int slot) => slot >= 0 && slot < slots.Count ? slots[slot].Left : 0;

        public bool Has(int slot, KitItem item) => Left(slot) > 0 && slots[slot].Item == item;

        // Gone from the save at once, so closing the game does not bring it back; one that came back with a life was paid before.
        public bool Use(int slot)
        {
            if (Left(slot) <= 0) return false;
            Slot used = slots[slot];
            bool paidBefore = used.Needed > 0 && used.Needed - used.Left < used.Paid;
            if (!paidBefore)
            {
                if (!save.Use(used.Item)) return false;
                used.Paid++;
            }
            used.Left--;
            return true;
        }

        internal void NewLife()
        {
            foreach (Slot slot in slots)
                if (slot.Needed > 0) slot.Left = slot.Needed;
        }
    }
}
