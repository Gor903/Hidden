using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // One item a level needs, and how many the player has.
    public readonly struct LevelNeed
    {
        public readonly KitItem Item;
        public readonly int Count;
        public readonly int Owned;

        public LevelNeed(KitItem item, int count, int owned)
        {
            Item = item;
            Count = count;
            Owned = owned;
        }

        public bool Met => Owned >= Count;
    }

    // What the level list says about one level at this moment.
    public sealed class LevelCard
    {
        public int Number { get; internal set; }
        public LevelDef Level { get; internal set; }
        // The level before it is won, or it is the first.
        public bool Open { get; internal set; }
        public IReadOnlyList<LevelNeed> Needs { get; internal set; }
        public IReadOnlyList<RewardLine> StillOpen { get; internal set; }
        // A prisoner's thing lies here and has not been found yet.
        public bool HidesThing { get; internal set; }
        public int MissingPrice { get; internal set; }
        public bool CanBuy { get; internal set; }

        public bool Playable => Open && MissingPrice == 0;
    }

    // The levels in their order and which of them the player may start.
    public sealed class LevelList
    {
        readonly IReadOnlyList<LevelDef> levels;
        readonly PlayerSave save;
        readonly int fullHearts;
        readonly string[] ids;
        readonly List<string> forThings = new List<string>();

        public LevelList(IReadOnlyList<LevelDef> levels, PlayerSave save, int fullHearts)
        {
            if (levels.Count == 0) throw new ArgumentException("There are no levels.", nameof(levels));
            this.levels = levels;
            this.save = save;
            this.fullHearts = fullHearts;
            ids = new string[levels.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = levels[i].id;
            Refresh();
        }

        public int Count => levels.Count;

        // All of them, in order; a level's number is its place here.
        public IReadOnlyList<string> Ids => ids;

        // Where a prisoner's thing may lie; the same list for good, so whoever holds it sees a level open.
        public IReadOnlyList<string> ThingIds => forThings;

        // A level already won stays open, whatever a later build puts before it.
        public bool IsOpen(int index) => index == 0 || save.HasWon(ids[index - 1]) || save.HasWon(ids[index]);

        public bool CanPlay(int index) => IsOpen(index) && save.HasAll(levels[index].needs);

        // After a win.
        public void Refresh()
        {
            forThings.Clear();
            for (int i = 0; i < ids.Length; i++)
                if (IsOpen(i) && !levels[i].NeedsItems) forThings.Add(ids[i]);
        }

        public LevelCard Card(int index)
        {
            LevelDef level = levels[index];
            var needs = new List<LevelNeed>();
            if (level.NeedsItems)
                foreach (NeedDef need in level.needs) needs.Add(new LevelNeed(need.Item, need.count, save.Owned(need.Item)));
            int price = save.MissingPrice(level.needs);
            return new LevelCard
            {
                Number = index + 1,
                Level = level,
                Open = IsOpen(index),
                Needs = needs,
                StillOpen = LevelPay.StillOpen(save, level, fullHearts),
                HidesThing = save.Help.HiddenIn(level.id),
                MissingPrice = price,
                CanBuy = price > 0 && price <= save.Money,
            };
        }

        public bool BuyMissing(int index) => IsOpen(index) && save.BuyMissing(levels[index].needs);
    }
}
