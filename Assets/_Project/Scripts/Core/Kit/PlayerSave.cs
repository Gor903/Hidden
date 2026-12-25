using System;

namespace Hidden.Core
{
    // The one owner of the save: clothes and money share a single text, so only one object may read and write it.
    public sealed class PlayerSave
    {
        readonly IWardrobeStore store;
        readonly Wallet wallet;

        public Wardrobe Wardrobe { get; }
        public EconomyDef Economy { get; }
        public int Money => wallet.Money;

        // Money or items changed.
        public event Action Changed;
        // Who paid and how much really arrived, once it is saved.
        public event Action<string, int> Earned;

        public PlayerSave(IWardrobeStore store, EconomyDef economy)
        {
            this.store = store;
            Economy = economy;
            Wardrobe = Wardrobe.Load(store.Load());
            wallet = Wallet.Load(Wardrobe.Money, economy);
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

        public bool Take(KitItem item) => Saved(wallet.Take(item));

        public bool Leave(KitItem item) => Saved(wallet.Leave(item));

        public void Write()
        {
            Wardrobe.Money = wallet.Save();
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
