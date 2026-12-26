using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Every price, pay and pack size and the items' numbers, as authored in Config/economy.json; no code holds a second copy.
    [Serializable]
    public class EconomyDef
    {
        // The level has two buttons for items.
        const int MostKinds = 2;
        // The shop's money tab has room for four cards.
        const int MostPacks = 4;

        public int maxMoney;
        public int maxOwned;
        public int kindsPerLevel;
        public int eachPerLevel;
        public GiftDef[] gift;
        // What each of the seven daily gifts pays; apart from `gift`, which is what a new player starts with.
        public int[] dailyGift;
        public PriceDef[] items;
        public BottleDef bottle;
        public SmokeDef smoke;
        public JammerDef jammer;
        public ShockDef shock;
        public KnifeDef knife;
        public GunDef gun;
        public PayDef[] jobs;
        public int jobsAtFullPayPerDay;
        public float laterJobShare;
        public StealDef steal;
        public RewardsDef rewards;
        public HelpDef help;
        public LoanDef loan;
        public LettersDef letters;
        public PackDef[] packs;

        public int Price(KitItem item)
        {
            string id = KitCatalogue.Of(item).Id;
            foreach (PriceDef priced in items)
                if (priced.id == id) return priced.price;
            throw new InvalidOperationException("The economy file has no price for '" + id + "'.");
        }

        public int JobPay(string job)
        {
            foreach (PayDef paid in jobs)
                if (paid.id == job) return paid.pay;
            throw new InvalidOperationException("The economy file has no pay for '" + job + "'.");
        }

        // Returns every authoring problem found, or an empty list when the file is usable.
        public List<string> Validate()
        {
            var problems = new List<string>();
            Above(problems, "maxMoney", maxMoney);
            Above(problems, "maxOwned", maxOwned);
            Above(problems, "eachPerLevel", eachPerLevel);
            Above(problems, "jobsAtFullPayPerDay", jobsAtFullPayPerDay);
            if (kindsPerLevel < 1 || kindsPerLevel > MostKinds) problems.Add("kindsPerLevel must be 1 to " + MostKinds);
            if (!(laterJobShare > 0f && laterJobShare <= 1f)) problems.Add("laterJobShare must be above 0 and at most 1");

            var ids = new HashSet<string>();
            foreach (PriceDef priced in items ?? Missing<PriceDef>(problems, "items"))
            {
                if (!KitCatalogue.TryGet(priced.id, out _)) problems.Add("items: unknown id '" + priced.id + "'");
                if (!ids.Add(priced.id)) problems.Add("items: '" + priced.id + "' is listed twice");
                Above(problems, "items: price of '" + priced.id + "'", priced.price);
                if (priced.price > maxMoney) problems.Add("items: '" + priced.id + "' costs more than anyone can hold");
            }
            foreach (KitItemDef def in KitCatalogue.All)
                if (!ids.Contains(def.Id)) problems.Add("items: no price for '" + def.Id + "'");

            foreach (GiftDef given in gift ?? Missing<GiftDef>(problems, "gift"))
            {
                if (!KitCatalogue.TryGet(given.id, out _)) problems.Add("gift: '" + given.id + "' cannot be given");
                Above(problems, "gift: count of '" + given.id + "'", given.count);
            }

            if (dailyGift == null || dailyGift.Length != GiftRecord.Round) problems.Add("dailyGift must list " + GiftRecord.Round + " amounts");
            else
                foreach (int amount in dailyGift) Above(problems, "dailyGift: every amount", amount);

            if (bottle == null) problems.Add("bottle is missing");
            else
            {
                Above(problems, "bottle.throwCells", bottle.throwCells);
                Above(problems, "bottle.hearCells", bottle.hearCells);
                Above(problems, "bottle.cellsPerSecond", bottle.cellsPerSecond);
                Above(problems, "bottle.minSeconds", bottle.minSeconds);
            }
            if (smoke == null) problems.Add("smoke is missing");
            else
            {
                Above(problems, "smoke.throwCells", smoke.throwCells);
                Above(problems, "smoke.widthCells", smoke.widthCells);
                Above(problems, "smoke.seconds", smoke.seconds);
                Above(problems, "smoke.cellsPerSecond", smoke.cellsPerSecond);
                Above(problems, "smoke.minSeconds", smoke.minSeconds);
            }
            if (jammer == null) problems.Add("jammer is missing");
            else Above(problems, "jammer.seconds", jammer.seconds);
            if (shock == null) problems.Add("shock is missing");
            else
            {
                Above(problems, "shock.rangeCells", shock.rangeCells);
                Above(problems, "shock.seconds", shock.seconds);
            }
            if (knife == null) problems.Add("knife is missing");
            else
            {
                Above(problems, "knife.rangeCells", knife.rangeCells);
                Above(problems, "knife.seconds", knife.seconds);
            }
            if (gun == null) problems.Add("gun is missing");
            else
            {
                Above(problems, "gun.rangeCells", gun.rangeCells);
                Above(problems, "gun.hearCells", gun.hearCells);
            }

            var paidJobs = new HashSet<string>();
            foreach (PayDef job in jobs ?? Missing<PayDef>(problems, "jobs"))
            {
                if (!JobCatalogue.TryGet(job.id, out _)) problems.Add("jobs: unknown id '" + job.id + "'");
                if (!paidJobs.Add(job.id)) problems.Add("jobs: '" + job.id + "' is listed twice");
                Above(problems, "jobs: pay of '" + job.id + "'", job.pay);
            }
            foreach (JobDef def in JobCatalogue.All)
                if (!paidJobs.Contains(def.Id)) problems.Add("jobs: no pay for '" + def.Id + "'");
            if (steal == null) problems.Add("steal is missing");
            else
            {
                Above(problems, "steal.rangeCells", steal.rangeCells);
                Above(problems, "steal.min", steal.min);
                if (steal.max < steal.min) problems.Add("steal.max must not be below steal.min");
            }
            if (rewards == null) problems.Add("rewards is missing");
            else
            {
                Above(problems, "rewards.unseen", rewards.unseen);
                Above(problems, "rewards.hearts", rewards.hearts);
                Above(problems, "rewards.fast", rewards.fast);
                Above(problems, "rewards.envelope", rewards.envelope);
                if (!(rewards.wonLevelShare > 0f && rewards.wonLevelShare <= 1f)) problems.Add("rewards.wonLevelShare must be above 0 and at most 1");
            }
            if (help == null) problems.Add("help is missing");
            else
            {
                Above(problems, "help.min", help.min);
                if (help.max < help.min) problems.Add("help.max must not be below help.min");
            }
            if (loan == null) problems.Add("loan is missing");
            else loan.Validate(problems);
            if (letters == null) problems.Add("letters is missing");
            else
            {
                Above(problems, "letters.job", letters.job);
                if (letters.help < 0 || letters.loan < 0) problems.Add("letters.help and letters.loan must not be negative");
            }

            if (packs != null && (packs.Length < 1 || packs.Length > MostPacks)) problems.Add("packs must list 1 to " + MostPacks);
            var packIds = new HashSet<string>();
            foreach (PackDef pack in packs ?? Missing<PackDef>(problems, "packs"))
            {
                if (!PaidRecord.CanHold(pack.id)) problems.Add("packs: '" + pack.id + "' is not a valid id");
                if (Catalogue.TryGet(pack.id, out _)) problems.Add("packs: '" + pack.id + "' is an item of the shop");
                if (!packIds.Add(pack.id)) problems.Add("packs: '" + pack.id + "' is listed twice");
                if (string.IsNullOrEmpty(pack.editorPrice)) problems.Add("packs: no editorPrice for '" + pack.id + "'");
                Above(problems, "packs: money in '" + pack.id + "'", pack.money);
            }
            return problems;
        }

        static T[] Missing<T>(List<string> problems, string name)
        {
            problems.Add(name + " is missing");
            return new T[0];
        }

        static void Above(List<string> problems, string name, float value)
        {
            if (!(value > 0f)) problems.Add(name + " must be above 0");
        }
    }

    [Serializable]
    public class PriceDef
    {
        public string id;
        public int price;
    }

    // What a new player starts with.
    [Serializable]
    public class GiftDef
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class PayDef
    {
        public string id;
        public int pay;
    }

    // What a guard carries, and how near his back the player must be.
    [Serializable]
    public class StealDef
    {
        public float rangeCells;
        public int min;
        public int max;
    }

    // Paid at the end of a won level: the first three once per level, the envelope and stealing at a share of it once the level was won.
    [Serializable]
    public class RewardsDef
    {
        public int unseen;
        public int hearts;
        public int fast;
        public int envelope;
        public float wonLevelShare;
    }

    // What bringing a prisoner his thing pays.
    [Serializable]
    public class HelpDef
    {
        public int min;
        public int max;
    }

    // Lending: the amounts on the three cards, how many finished levels or jobs it lasts, and who borrows.
    [Serializable]
    public class LoanDef
    {
        public const int Cards = 3;

        // Smallest first.
        public int[] amounts;
        public int finishes;
        public BorrowerDef[] borrowers;
        // How often an honest offer has its one bad clue, and a lying one has only bad ones.
        public float oneBadShare;
        public float allBadShare;

        public int Smallest => amounts[0];
        public int Largest => amounts[amounts.Length - 1];

        public int HighestPercent
        {
            get
            {
                int highest = 0;
                foreach (BorrowerDef borrower in borrowers) highest = Math.Max(highest, borrower.percent);
                return highest;
            }
        }

        // Null for a prisoner who never borrows.
        public BorrowerDef Of(string id)
        {
            foreach (BorrowerDef borrower in borrowers)
                if (borrower.id == id) return borrower;
            return null;
        }

        public bool Offers(int amount) => Array.IndexOf(amounts, amount) >= 0;

        // Halves round up, for the player.
        public static int Back(int amount, int percent) => (int)Math.Round(amount * (100.0 + percent) / 100.0, MidpointRounding.AwayFromZero);

        internal void Validate(List<string> problems)
        {
            if (amounts == null || amounts.Length != Cards) problems.Add("loan.amounts must list " + Cards + " amounts");
            else
                for (int i = 0; i < amounts.Length; i++)
                    if (amounts[i] <= (i == 0 ? 0 : amounts[i - 1])) problems.Add("loan.amounts must be above 0 and grow");
            if (finishes < 1) problems.Add("loan.finishes must be above 0");
            if (!IsShare(oneBadShare) || !IsShare(allBadShare)) problems.Add("loan.oneBadShare and loan.allBadShare must be from 0 to 1");
            if (borrowers == null || borrowers.Length == 0)
            {
                problems.Add("loan.borrowers is missing");
                return;
            }
            var ids = new HashSet<string>();
            foreach (BorrowerDef borrower in borrowers)
            {
                if (!Roster.TryRoom(borrower.id, out _)) problems.Add("loan: unknown prisoner '" + borrower.id + "'");
                if (!ids.Add(borrower.id)) problems.Add("loan: '" + borrower.id + "' is listed twice");
                if (borrower.percent < 1) problems.Add("loan: percent of '" + borrower.id + "' must be above 0");
                if (!IsShare(borrower.paysShare)) problems.Add("loan: paysShare of '" + borrower.id + "' must be from 0 to 1");
            }
        }

        static bool IsShare(float value) => value >= 0f && value <= 1f;
    }

    [Serializable]
    public class BorrowerDef
    {
        public string id;
        public int percent;
        // How often he means to pay; the clues tell which it is this time.
        public float paysShare;
    }

    // How often a bubble is about each kind, as parts of the sum of those that are possible.
    [Serializable]
    public class LettersDef
    {
        public int job;
        public int help;
        public int loan;
    }

    // Money sold for real money; the shown price is the fake store's, a player build asks the real one.
    [Serializable]
    public class PackDef
    {
        public string id;
        public int money;
        public string editorPrice;
    }

    [Serializable]
    public class BottleDef
    {
        public float throwCells;
        public float hearCells;
        public float cellsPerSecond;
        public float minSeconds;
    }

    [Serializable]
    public class SmokeDef
    {
        public float throwCells;
        public float widthCells;
        public float seconds;
        public float cellsPerSecond;
        public float minSeconds;
    }

    [Serializable]
    public class JammerDef
    {
        public float seconds;
    }

    [Serializable]
    public class ShockDef
    {
        public float rangeCells;
        public float seconds;
    }

    [Serializable]
    public class KnifeDef
    {
        public float rangeCells;
        public float seconds;
    }

    // Both reach across any level of today's size.
    [Serializable]
    public class GunDef
    {
        public float rangeCells;
        public float hearCells;
    }
}
