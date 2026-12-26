using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // What the player owns and wears, and its save text; a damaged or edited save can never put on something not owned.
    public sealed class Wardrobe
    {
        const int Version = 1;
        const string OwnedPrefix = "owned=";
        const string WornPrefix = "worn=";
        const string MoneyPrefix = "money=";
        const string LevelsPrefix = "levels=";
        const string JobsPrefix = "jobs=";
        const string GiftPrefix = "gift=";
        const string HelpPrefix = "help=";
        const string LoanPrefix = "loan=";
        const string LiarsPrefix = "liars=";
        const string PaidPrefix = "paid=";
        const char PartSeparator = '|';
        const char ItemSeparator = ',';
        const int MaxIdLength = 64;
        // Bounds on what this build cannot check, so a damaged or hostile save stays small; items it knows are never cut.
        const int MaxUnknownOwned = 256;
        const int MaxKeptLength = 4096;

        // Paid items only, in the order they were got; ids this build does not know stay so a newer save is not lost.
        readonly List<string> owned = new List<string>();
        // Sections this build does not know, written back untouched so going back to an older build loses nothing.
        readonly List<string> kept = new List<string>();
        int unknownOwned;
        // The higher of the save's and this build's, so a newer build still sees its own number.
        int version = Version;

        public Look Worn { get; private set; } = Look.Default;

        // The wallet's part of the text, null when the save has none; the wardrobe only carries it.
        public string Money { get; set; }

        // The won levels' part, null or empty when none was won; only carried too.
        public string Levels { get; set; }

        // The job counts' part, null or empty before the first job; only carried too.
        public string Jobs { get; set; }

        // The daily gift's part, null or empty before the first one; only carried too.
        public string Gift { get; set; }

        // The parts of the request taken on, the loan that is out and the prisoners who lied, null or empty without them; only carried too.
        public string Help { get; set; }
        public string Loan { get; set; }
        public string Liars { get; set; }

        // The marks of the purchases that already paid, null or empty before the first one; only carried too.
        public string Paid { get; set; }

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
            var sections = new List<string>
            {
                version.ToString(CultureInfo.InvariantCulture),
                OwnedPrefix + string.Join(ItemSeparator.ToString(), owned),
                WornPrefix + string.Join(ItemSeparator.ToString(), worn),
            };
            // The wallet's own text is always shorter; only a damaged one that no wallet has read can be this long.
            if (Money != null && Money.Length <= MaxKeptLength) sections.Add(MoneyPrefix + Money);
            if (!string.IsNullOrEmpty(Levels) && Levels.Length <= MaxKeptLength) sections.Add(LevelsPrefix + Levels);
            if (!string.IsNullOrEmpty(Jobs) && Jobs.Length <= MaxKeptLength) sections.Add(JobsPrefix + Jobs);
            if (!string.IsNullOrEmpty(Gift) && Gift.Length <= MaxKeptLength) sections.Add(GiftPrefix + Gift);
            if (!string.IsNullOrEmpty(Help) && Help.Length <= MaxKeptLength) sections.Add(HelpPrefix + Help);
            if (!string.IsNullOrEmpty(Loan) && Loan.Length <= MaxKeptLength) sections.Add(LoanPrefix + Loan);
            if (!string.IsNullOrEmpty(Liars) && Liars.Length <= MaxKeptLength) sections.Add(LiarsPrefix + Liars);
            if (!string.IsNullOrEmpty(Paid) && Paid.Length <= MaxKeptLength) sections.Add(PaidPrefix + Paid);
            sections.AddRange(kept);
            return string.Join(PartSeparator.ToString(), sections);
        }

        // Never throws: each section is read on its own, so damage to one never costs the purchases in another.
        public static Wardrobe Load(string text)
        {
            var wardrobe = new Wardrobe();
            if (string.IsNullOrEmpty(text)) return wardrobe;
            string[] sections = text.Split(PartSeparator);
            wardrobe.version = Math.Max(Version, VersionIn(sections[0]));

            var worn = new List<string>();
            int keptLength = 0;
            foreach (string section in sections)
            {
                if (section.StartsWith(OwnedPrefix, StringComparison.Ordinal)) wardrobe.ReadOwned(section.Substring(OwnedPrefix.Length));
                else if (section.StartsWith(WornPrefix, StringComparison.Ordinal)) worn.Add(section.Substring(WornPrefix.Length));
                else if (section.StartsWith(MoneyPrefix, StringComparison.Ordinal)) wardrobe.ReadMoney(section.Substring(MoneyPrefix.Length));
                else if (section.StartsWith(LevelsPrefix, StringComparison.Ordinal)) wardrobe.ReadLevels(section.Substring(LevelsPrefix.Length));
                else if (section.StartsWith(JobsPrefix, StringComparison.Ordinal)) wardrobe.ReadJobs(section.Substring(JobsPrefix.Length));
                else if (section.StartsWith(GiftPrefix, StringComparison.Ordinal)) wardrobe.ReadGift(section.Substring(GiftPrefix.Length));
                else if (section.StartsWith(HelpPrefix, StringComparison.Ordinal)) wardrobe.Help = Joined(wardrobe.Help, section.Substring(HelpPrefix.Length));
                else if (section.StartsWith(LoanPrefix, StringComparison.Ordinal)) wardrobe.Loan = Joined(wardrobe.Loan, section.Substring(LoanPrefix.Length));
                else if (section.StartsWith(LiarsPrefix, StringComparison.Ordinal)) wardrobe.Liars = Joined(wardrobe.Liars, section.Substring(LiarsPrefix.Length));
                else if (section.StartsWith(PaidPrefix, StringComparison.Ordinal)) wardrobe.Paid = Joined(wardrobe.Paid, section.Substring(PaidPrefix.Length));
                else if (IsSection(section) && keptLength + section.Length <= MaxKeptLength)
                {
                    keptLength += section.Length;
                    wardrobe.kept.Add(section);
                }
            }

            // Last, because what is worn is checked against everything owned.
            wardrobe.ReadWorn(string.Join(ItemSeparator.ToString(), worn));
            return wardrobe;
        }

        // Whole, because only the wallet can tell its amounts from junk, and it is the one that keeps the junk small.
        void ReadMoney(string text) => Money = Money == null ? text : Money + ItemSeparator + text;

        void ReadLevels(string text) => Levels = Levels == null ? text : Levels + ItemSeparator + text;

        void ReadJobs(string text) => Jobs = Jobs == null ? text : Jobs + ItemSeparator + text;

        void ReadGift(string text) => Gift = Gift == null ? text : Gift + ItemSeparator + text;

        static string Joined(string before, string text) => before == null ? text : before + ItemSeparator + text;

        void ReadOwned(string ids)
        {
            foreach (string id in ids.Split(ItemSeparator))
            {
                bool known = Catalogue.TryGet(id, out ItemDef item);
                if (!IsValidId(id) || known && item.Free || !known && unknownOwned >= MaxUnknownOwned || owned.Contains(id)) continue;
                owned.Add(id);
                if (!known) unknownOwned++;
            }
        }

        void ReadWorn(string ids)
        {
            var taken = new HashSet<ItemSlot>();
            foreach (string id in ids.Split(ItemSeparator))
            {
                if (!Catalogue.TryGet(id, out ItemDef item) || !Owns(id)) continue;
                if (item.Slot != ItemSlot.Extra && !taken.Add(item.Slot)) continue;
                Worn = Worn.With(item);
            }
        }

        // Zero when it is not a version number.
        static int VersionIn(string text) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;

        // A name and "=" as in the sections above; a piece cut off before that says nothing worth keeping.
        static bool IsSection(string text)
        {
            int nameEnd = text.IndexOf('=');
            return nameEnd > 0 && IsValidId(text.Substring(0, nameEnd));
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
