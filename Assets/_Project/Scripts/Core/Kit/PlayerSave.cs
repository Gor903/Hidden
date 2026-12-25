using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The one owner of the save: clothes, money, won levels, job counts and the daily gift share a single text, so only one object may read and write it.
    public sealed class PlayerSave
    {
        const string GiftSource = "daily_gift";

        readonly IWardrobeStore store;
        readonly Wallet wallet;
        readonly LevelRecord levels;
        readonly JobRecord jobs;
        readonly GiftRecord gift;
        readonly IDaySource days;

        public Wardrobe Wardrobe { get; }
        public EconomyDef Economy { get; }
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
        }

        public int Owned(KitItem item) => wallet.Owned(item);

        public bool Takes(KitItem item) => wallet.Takes(item);

        public bool HasRoom => wallet.HasRoom;

        public bool CanBuy(KitItem item) => wallet.CanBuy(item);

        // The money leaves and the item arrives in the same write.
        public bool Buy(KitItem item) => Saved(wallet.Buy(item));

        public bool Use(KitItem item) => Saved(wallet.Use(item));

        // Any payer may call it: a job, a side task, a purchase; the source only names who paid.
        public bool Earn(string source, int amount)
        {
            int before = Money;
            if (!Saved(wallet.Add(amount))) return false;
            Earned?.Invoke(source, Money - before);
            return true;
        }

        public bool HasWon(string level) => levels.Won(level);

        public bool WasPaid(string level, string reward) => levels.Paid(level, reward);

        // The money and the marks go in one write, so closing the game neither loses a reward nor pays it twice; the level is the source.
        public void Win(string level, int amount, IReadOnlyList<string> onceOnly)
        {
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

        // The money and the count go in one write, so closing the game neither loses a pay nor gives a full one twice; returns the pay.
        public int FinishJob(string job)
        {
            int pay = JobPay(job);
            jobs.Finish(job, days.Today);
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

        public bool Take(KitItem item) => Saved(wallet.Take(item));

        public bool Leave(KitItem item) => Saved(wallet.Leave(item));

        public void Write()
        {
            Wardrobe.Money = wallet.Save();
            Wardrobe.Levels = levels.Save();
            Wardrobe.Jobs = jobs.Save();
            Wardrobe.Gift = gift.Save();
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
