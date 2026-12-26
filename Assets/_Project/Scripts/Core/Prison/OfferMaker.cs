using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Decides what a new bubble is about, from the save and a seed; the bubbles' places and times stay with Letters.
    public sealed class OfferMaker
    {
        // A stream of its own, so what is asked never changes who asks and when.
        const ulong Salt = 0x4F46464552535F31UL;
        const int Nobody = -1;
        // A liar shows at least this many bad clues, and an honest man fewer.
        const int LiarsClues = 2;

        readonly PlayerSave save;
        // The levels the player can already play, in their order.
        readonly IReadOnlyList<string> levels;
        readonly IReadOnlyList<string> jobs;
        readonly Rng rng;

        public OfferMaker(PlayerSave save, IReadOnlyList<string> levels, ulong seed, IReadOnlyList<string> jobs = null)
        {
            this.save = save;
            this.levels = levels;
            this.jobs = jobs ?? JobCatalogue.Ready;
            rng = new Rng(seed ^ Salt);
        }

        // He already waits for his thing, so he asks for nothing else.
        internal bool Busy(int room) => save.Help.Active && save.Help.Room == room;

        // The accepted request takes one of the bubbles' places, since it shows one once the thing is found.
        internal int Kept => save.Help.Active ? 1 : 0;

        // Who waits for the thing the player has with him, or -1.
        internal int ThingRoom => save.Help.Found ? save.Help.Room : Nobody;

        internal bool Can(LetterKind kind, int room)
        {
            switch (kind)
            {
                case LetterKind.Help: return !save.Help.Active && levels.Count > 0;
                case LetterKind.Loan: return !save.Loan.Active && save.Economy.loan.Of(Roster.Ids[room]) != null && save.Money >= save.Economy.loan.Smallest;
                default: return true;
            }
        }

        internal void Fill(Offer offer, int room)
        {
            LettersDef shares = save.Economy.letters;
            int help = Can(LetterKind.Help, room) ? shares.help : 0;
            int loan = Can(LetterKind.Loan, room) ? shares.loan : 0;
            int roll = rng.Next(shares.job + help + loan);
            if (roll < help) FillHelp(offer);
            else if (roll < help + loan) FillLoan(offer, room, rng.NextDouble() < save.Economy.loan.Of(Roster.Ids[room]).paysShare);
            else FillJob(offer);
        }

        internal void Fill(Offer offer, int room, LetterKind kind, bool willPay, string job)
        {
            if (kind == LetterKind.Help) FillHelp(offer);
            else if (kind == LetterKind.Loan) FillLoan(offer, room, willPay);
            else FillJob(offer, job);
        }

        // Every ready job is as likely as another.
        void FillJob(Offer offer, string job = null)
        {
            offer.Kind = LetterKind.Job;
            offer.Job = job ?? jobs[rng.Next(jobs.Count)];
        }

        void FillHelp(Offer offer)
        {
            offer.Kind = LetterKind.Help;
            offer.Thing = ThingCatalogue.All[rng.Next(ThingCatalogue.All.Count)].Id;
            offer.Level = levels[rng.Next(levels.Count)];
            offer.Pay = rng.Range(save.Economy.help.min, save.Economy.help.max);
        }

        void FillLoan(Offer offer, int room, bool willPay)
        {
            LoanDef loan = save.Economy.loan;
            offer.Kind = LetterKind.Loan;
            offer.WillPay = willPay;
            bool lied = save.Loan.LiedLast(room);
            // His last lie is always told, so an honest man with one behind him has exactly that bad clue.
            int bad = willPay
                ? lied || rng.NextDouble() < loan.oneBadShare ? 1 : 0
                : rng.NextDouble() < loan.allBadShare ? Offer.ClueCount : LiarsClues;
            Clues(offer.ClueList, room, bad, lied);
        }

        // The first clue is what the player sees, the other two are what two different prisoners say.
        void Clues(Clue[] clues, int borrower, int bad, bool lied)
        {
            int teller = lied ? 1 + rng.Next(Offer.ClueCount - 1) : 0;
            int speaker = Other(borrower, borrower);
            int second = Other(borrower, speaker);
            int left = clues.Length;
            if (teller > 0)
            {
                bad--;
                left--;
            }
            string said = null;
            for (int i = 0; i < clues.Length; i++)
            {
                int who = i == 0 ? 0 : i == 1 ? speaker : second;
                if (i > 0 && i == teller)
                {
                    clues[i] = new Clue(Strings.Key.ClueLiedToYou, who, true);
                    continue;
                }
                bool isBad = rng.Next(left--) < bad;
                if (isBad) bad--;
                string[] words = i == 0 ? isBad ? ClueBook.BadSigns : ClueBook.GoodSigns : isBad ? ClueBook.BadWords : ClueBook.GoodWords;
                string key = Pick(words, said);
                if (i > 0) said = key;
                clues[i] = new Clue(key, who, isBad);
            }
        }

        // Anyone but the player and these two, who may be the same man.
        int Other(int borrower, int speaker)
        {
            int low = Math.Min(borrower, speaker);
            int high = Math.Max(borrower, speaker);
            int room = 1 + rng.Next(PrisonMap.Rooms - (low == high ? 2 : 3));
            if (room >= low) room++;
            if (high != low && room >= high) room++;
            return room;
        }

        // Never the words the first speaker has just used.
        string Pick(string[] words, string used)
        {
            int taken = used == null ? -1 : Array.IndexOf(words, used);
            int at = rng.Next(taken < 0 ? words.Length : words.Length - 1);
            return words[taken >= 0 && at >= taken ? at + 1 : at];
        }
    }
}
