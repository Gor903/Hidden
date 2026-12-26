using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The one owner of the save: clothes, money, won levels, job counts, the daily gift, the request taken on, the loan and the paid purchases share a single text, so only one object may read and write it.
    public sealed class PlayerSave
    {
        const string GiftSource = "daily_gift";
        const string HelpSource = "help";
        const string LoanSource = "loan";

        readonly IWardrobeStore store;
        readonly Wallet wallet;
        readonly LevelRecord levels;
        readonly JobRecord jobs;
        readonly GiftRecord gift;
        readonly PaidRecord paid;
        readonly IDaySource days;

        public Wardrobe Wardrobe { get; }
        public EconomyDef Economy { get; }
        public HelpRecord Help { get; }
        public LoanRecord Loan { get; }
        public int Money => wallet.Money;

        // Money or items changed.
        public event Action Changed;
        // Who paid and how much really arrived, once it is saved.
        public event Action<string, int> Earned;

        public PlayerSave(IWardrobeStore store, EconomyDef economy, IDaySource days = null)
        {
            this.store = store;
            this.days = days ?? new UnknownDay();
            Economy = economy;
            Wardrobe = Wardrobe.Load(store.Load());
            wallet = Wallet.Load(Wardrobe.Money, economy);
            levels = LevelRecord.Load(Wardrobe.Levels);
            jobs = JobRecord.Load(Wardrobe.Jobs);
            gift = GiftRecord.Load(Wardrobe.Gift);
            paid = PaidRecord.Load(Wardrobe.Paid);
            Help = HelpRecord.Load(Wardrobe.Help, economy.help);
            Loan = LoanRecord.Load(Wardrobe.Loan, Wardrobe.Liars, economy.loan);
        }

        public int Owned(KitItem item) => wallet.Owned(item);

        public bool Takes(KitItem item) => wallet.Takes(item);

        public bool HasRoom => wallet.HasRoom;

        public bool CanBuy(KitItem item) => wallet.CanBuy(item);

        // The money leaves and the item arrives in the same write.
        public bool Buy(KitItem item) => Saved(wallet.Buy(item));

        public bool HasAll(IReadOnlyList<NeedDef> needs)
        {
            for (int i = 0; needs != null && i < needs.Count; i++)
                if (wallet.Missing(needs[i]) > 0) return false;
            return true;
        }

        public int MissingPrice(IReadOnlyList<NeedDef> needs) => wallet.MissingPrice(needs);

        // Everything a level still lacks, in one write; the items picked for other levels stay as they are.
        public bool BuyMissing(IReadOnlyList<NeedDef> needs) => Saved(wallet.BuyMissing(needs));

        public bool Use(KitItem item) => Saved(wallet.Use(item));

        // Any payer may call it: a job, a side task, a purchase; the source only names who paid.
        public bool Earn(string source, int amount)
        {
            int before = Money;
            if (!Saved(wallet.Add(amount))) return false;
            Earned?.Invoke(source, Money - before);
            return true;
        }

        // Asked before a pack is bought, so real money never buys what he cannot hold.
        public bool Fits(int amount) => (long)Money + amount <= Economy.maxMoney;

        // The money and the mark go in one write; false when this purchase was paid before. It always writes, since an earlier write may have failed.
        public bool PayPack(PackDef pack, string token)
        {
            bool isNew = paid.Add(pack.id, token);
            if (isNew) wallet.AddBought(pack.money);
            Saved(true);
            if (isNew) Earned?.Invoke(pack.id, pack.money);
            return isNew;
        }

        public bool HasWon(string level) => levels.Won(level);

        // For the editor's menu: a win that pays nothing and counts for no loan.
        public void MarkWon(IReadOnlyList<string> ids)
        {
            foreach (string id in ids) levels.Win(id);
            Saved(true);
        }

        public bool WasPaid(string level, string reward) => levels.Paid(level, reward);

        // The money, the marks, the found thing and the loan's count go in one write, so closing the game neither loses a reward nor pays it twice; the level is the source.
        public void Win(string level, int amount, IReadOnlyList<string> onceOnly, bool thingFound = false)
        {
            Loan.CountDown();
            if (thingFound) Help.Find();
            levels.Win(level);
            foreach (string reward in onceOnly) levels.Pay(level, reward);
            if (Earn(level, amount)) return;
            Write();
        }

        // What finishing the job would pay now; halves round up.
        public int JobPay(string job)
        {
            int pay = Economy.JobPay(job);
            if (jobs.Done(job, days.Today) < Economy.jobsAtFullPayPerDay) return pay;
            return (int)Math.Round((double)pay * Economy.laterJobShare, MidpointRounding.AwayFromZero);
        }

        // The money, the count and the loan's count go in one write, so closing the game neither loses a pay nor gives a full one twice; returns the pay.
        public int FinishJob(string job)
        {
            int pay = JobPay(job);
            jobs.Finish(job, days.Today);
            Loan.CountDown();
            if (!Earn(job, pay)) Write();
            return pay;
        }

        public GiftState Gift => gift.StateOn(days.Today);

        // Which of the seven gifts the state is about, from 0.
        public int GiftIndex => gift.IndexOn(days.Today);

        // The money and the day go in one write, so closing the game neither loses a gift nor gives it twice; false when none is ready.
        public bool TakeGift()
        {
            int? today = days.Today;
            int index = gift.IndexOn(today);
            if (!today.HasValue || !gift.Take(today.Value)) return false;
            if (!Earn(GiftSource, Economy.dailyGift[index])) Write();
            return true;
        }

        // At the start of the game: a request from a build with other levels stays possible.
        public void KeepHelpIn(IReadOnlyList<string> levels) => Help.KeepIn(levels);

        // False while another request is under way.
        public bool TakeRequest(int room, Offer offer)
        {
            if (offer.Kind != LetterKind.Help || Help.Active) return false;
            Help.Start(room, offer);
            return Saved(true);
        }

        // The pay arrives and the request goes in one write; returns the pay, or 0 with nothing to give.
        public int GiveThing()
        {
            if (!Help.Found) return 0;
            int pay = Help.Pay;
            Help.End();
            if (!Earn(HelpSource, pay)) Write();
            return pay;
        }

        // What he promises for that much.
        public int BackFor(int room, int amount) => LoanDef.Back(amount, Economy.loan.Of(Roster.Ids[room]).percent);

        // The money leaves and the loan is noted in one write; false while one is out, or when the amount is not on offer or not there.
        public bool Lend(int room, int amount, Offer offer)
        {
            if (offer.Kind != LetterKind.Loan || Loan.Active || !Economy.loan.Offers(amount) || !wallet.Spend(amount)) return false;
            Loan.Start(room, amount, BackFor(room, amount), Economy.loan.finishes, offer.WillPay);
            return Saved(true);
        }

        // Pays a loan that is due, or remembers the lie, and removes it in one write; null when none is due.
        public LoanEnd? SettleLoan()
        {
            if (!Loan.Due) return null;
            LoanEnd end = Loan.End();
            if (!end.Paid || !Earn(LoanSource, end.Amount)) Write();
            return end;
        }

        public bool Take(KitItem item) => Saved(wallet.Take(item));

        public bool Leave(KitItem item) => Saved(wallet.Leave(item));

        public void Write()
        {
            Wardrobe.Money = wallet.Save();
            Wardrobe.Levels = levels.Save();
            Wardrobe.Jobs = jobs.Save();
            Wardrobe.Gift = gift.Save();
            Wardrobe.Help = Help.Save();
            Wardrobe.Loan = Loan.Save();
            Wardrobe.Liars = Loan.SaveLiars();
            Wardrobe.Paid = paid.Save();
            store.Save(Wardrobe.Save());
        }

        bool Saved(bool changed)
        {
            if (!changed) return false;
            Write();
            Changed?.Invoke();
            return true;
        }
    }
}
