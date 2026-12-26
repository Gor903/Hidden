using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // Money, escape items and the kinds picked for a level, and their part of the save text; nothing here writes the save.
    public sealed class Wallet
    {
        const string MoneyField = "cash";
        const string TakenField = "take";
        const char FieldSeparator = ',';
        const char NameEnd = ':';
        const char IdSeparator = '.';
        const int MaxUnreadLength = 1024;

        readonly EconomyDef economy;
        readonly int[] owned = new int[KitCatalogue.All.Count];
        readonly List<KitItem> taken = new List<KitItem>();
        // Fields this build cannot read, written back so a newer build or a repair can.
        readonly List<string> unread = new List<string>();

        public int Money { get; private set; }

        Wallet(EconomyDef economy)
        {
            this.economy = economy;
        }

        public int Owned(KitItem item) => owned[(int)item];

        public bool Takes(KitItem item) => taken.Contains(item);

        public bool HasRoom => taken.Count < economy.kindsPerLevel;

        public bool CanBuy(KitItem item) => Money >= economy.Price(item) && Owned(item) < economy.maxOwned;

        public bool Buy(KitItem item)
        {
            if (!CanBuy(item)) return false;
            Money -= economy.Price(item);
            owned[(int)item]++;
            Take(item);
            return true;
        }

        // What the level still lacks, in items of one kind.
        public int Missing(NeedDef need) => Math.Max(0, need.count - Owned(need.Item));

        public int MissingPrice(IReadOnlyList<NeedDef> needs)
        {
            int price = 0;
            for (int i = 0; needs != null && i < needs.Count; i++) price += Missing(needs[i]) * economy.Price(needs[i].Item);
            return price;
        }

        // All that is missing or nothing; the level takes them along by itself, so his own picks stay.
        public bool BuyMissing(IReadOnlyList<NeedDef> needs)
        {
            int price = MissingPrice(needs);
            if (price <= 0 || price > Money) return false;
            Money -= price;
            foreach (NeedDef need in needs) owned[(int)need.Item] += Missing(need);
            return true;
        }

        // Stops at the most anyone can hold; false when nothing was added.
        public bool Add(int amount)
        {
            long next = Math.Min((long)Money + Math.Max(0, amount), economy.maxMoney);
            if (next <= Money) return false;
            Money = (int)next;
            return true;
        }

        // Paid with real money, so all of it arrives, even above the most that can be earned.
        internal void AddBought(int amount) => Money = (int)Math.Min((long)Money + Math.Max(0, amount), int.MaxValue);

        public bool Spend(int amount)
        {
            if (amount <= 0 || amount > Money) return false;
            Money -= amount;
            return true;
        }

        // The last one of a kind also frees its place in the kit.
        public bool Use(KitItem item)
        {
            if (Owned(item) <= 0) return false;
            owned[(int)item]--;
            if (Owned(item) == 0) taken.Remove(item);
            return true;
        }

        public bool Take(KitItem item)
        {
            if (!HasRoom || Takes(item) || Owned(item) <= 0) return false;
            taken.Add(item);
            return true;
        }

        public bool Leave(KitItem item) => taken.Remove(item);

        public string Save()
        {
            var fields = new List<string> { Field(MoneyField, Money) };
            foreach (KitItemDef def in KitCatalogue.All)
                if (Owned(def.Item) > 0) fields.Add(Field(def.Id, Owned(def.Item)));
            if (taken.Count > 0) fields.Add(TakenField + NameEnd + string.Join(IdSeparator.ToString(), taken.ConvertAll(t => KitCatalogue.Of(t).Id)));
            fields.AddRange(unread);
            return string.Join(FieldSeparator.ToString(), fields);
        }

        // Never throws. A save from before there was money holds no readable field, and that alone earns the gift, so it is given once.
        public static Wallet Load(string text, EconomyDef economy)
        {
            var wallet = new Wallet(economy);
            bool readAny = false;
            var picks = new List<string>();
            int unreadLength = 0;
            foreach (string field in (text ?? "").Split(FieldSeparator))
            {
                if (wallet.Read(field, picks)) readAny = true;
                else if (field.Length > 0 && unreadLength + field.Length <= MaxUnreadLength)
                {
                    unreadLength += field.Length;
                    wallet.unread.Add(field);
                }
            }
            if (!readAny) wallet.GiveGift();
            // Last, because a kind is only taken while some are owned.
            foreach (string id in picks)
                if (KitCatalogue.TryGet(id, out KitItemDef def)) wallet.Take(def.Item);
            return wallet;
        }

        bool Read(string field, List<string> picks)
        {
            int end = field.IndexOf(NameEnd);
            if (end <= 0) return false;
            string name = field.Substring(0, end);
            string value = field.Substring(end + 1);
            if (name == TakenField)
            {
                picks.AddRange(value.Split(IdSeparator));
                return true;
            }
            bool money = name == MoneyField;
            KitItemDef def = null;
            if (!money && !KitCatalogue.TryGet(name, out def)) return false;
            if (!TryCount(value, out int count)) return false;
            // A doubled field is damage, and the player gets the better of the two.
            if (money) Money = Math.Max(Money, count);
            else owned[(int)def.Item] = Math.Max(Owned(def.Item), count);
            return true;
        }

        void GiveGift()
        {
            foreach (GiftDef given in economy.gift)
            {
                if (!KitCatalogue.TryGet(given.id, out KitItemDef def)) continue;
                owned[(int)def.Item] += given.count;
                Take(def.Item);
            }
        }

        // The digits up to the first damage; a number too long to hold is the largest one, not a loss.
        static bool TryCount(string text, out int count)
        {
            long total = 0;
            int digits = 0;
            while (digits < text.Length && text[digits] >= '0' && text[digits] <= '9')
            {
                total = Math.Min(int.MaxValue, total * 10 + (text[digits] - '0'));
                digits++;
            }
            count = (int)total;
            return digits > 0;
        }

        static string Field(string name, int value) => name + NameEnd + value.ToString(CultureInfo.InvariantCulture);
    }
}
