using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // A fake store for the editor that sells at the editor price; like a real one it keeps every unfinished purchase, but what it sold only until the game is started again.
    public sealed class EditorPurchaseService : IPurchaseService
    {
        const string PaidWord = "paid";
        const string WaitWord = "wait";
        const char EntrySeparator = ';';
        const char WordSeparator = ':';

        sealed class Unfinished
        {
            public Purchase Purchase;
            public bool Paid;
        }

        readonly Dictionary<string, ProductDef> listed = new Dictionary<string, ProductDef>();
        readonly List<string> sold = new List<string>();
        readonly List<Unfinished> unfinished = new List<Unfinished>();
        readonly IWardrobeStore memory;
        readonly Func<StoreAnswer> answer;
        bool pricesKnown;

        public event Action<Purchase> Bought;
        public event Action<string> Restored;
        public event Action<string, BuyEnd> Stopped;
        public event Action Changed;

        // Passing false acts out a store whose prices arrive late.
        public EditorPurchaseService(bool pricesKnown = true, IWardrobeStore memory = null, Func<StoreAnswer> answer = null)
        {
            this.pricesKnown = pricesKnown;
            this.memory = memory ?? new MemoryWardrobeStore();
            this.answer = answer ?? (() => StoreAnswer.Pays);
            Recall(this.memory.Load());
        }

        public void Init(IReadOnlyList<ProductDef> products)
        {
            listed.Clear();
            foreach (ProductDef product in products) listed[product.Id] = product;
            RaiseAll(unfinished.FindAll(u => u.Paid));
        }

        public void ShowPrices()
        {
            pricesKnown = true;
            Changed?.Invoke();
        }

        public bool CanBuy(string productId) => Product(productId) != null && !IsWaiting(productId);

        public bool IsWaiting(string productId) => unfinished.Exists(u => !u.Paid && u.Purchase.ProductId == productId);

        public string Price(string productId) => Product(productId)?.EditorPrice ?? "";

        public void Buy(string productId)
        {
            if (!CanBuy(productId)) return;
            Unfinished open = unfinished.Find(u => u.Purchase.ProductId == productId);
            if (open != null)
            {
                Raise(open.Purchase);
                return;
            }
            if (sold.Contains(productId)) return;
            switch (answer())
            {
                case StoreAnswer.Cancels:
                    Stopped?.Invoke(productId, BuyEnd.Cancelled);
                    break;
                case StoreAnswer.Fails:
                    Stopped?.Invoke(productId, BuyEnd.Failed);
                    break;
                case StoreAnswer.Waits:
                    Note(productId, false);
                    Stopped?.Invoke(productId, BuyEnd.Waiting);
                    Changed?.Invoke();
                    break;
                case StoreAnswer.ClosesBeforePaying:
                    Note(productId, true);
                    break;
                default:
                    Raise(Note(productId, true));
                    break;
            }
        }

        public void Finish(Purchase purchase)
        {
            if (answer() == StoreAnswer.ClosesBeforeFinishing) return;
            if (unfinished.RemoveAll(u => u.Paid && u.Purchase.ProductId == purchase.ProductId && u.Purchase.Token == purchase.Token) > 0) Remember();
        }

        // What a parent or the bank does later, for every purchase that waits for it.
        public void Approve()
        {
            List<Unfinished> approved = unfinished.FindAll(u => !u.Paid);
            if (approved.Count == 0) return;
            foreach (Unfinished waiting in approved) waiting.Paid = true;
            Remember();
            RaiseAll(approved);
        }

        public void Decline()
        {
            List<Unfinished> declined = unfinished.FindAll(u => !u.Paid);
            if (declined.Count == 0) return;
            unfinished.RemoveAll(u => !u.Paid);
            Remember();
            foreach (Unfinished waiting in declined) Stopped?.Invoke(waiting.Purchase.ProductId, BuyEnd.Failed);
            Changed?.Invoke();
        }

        public void Restore(Action<RestoreResult> onDone)
        {
            foreach (string id in sold.ToArray()) Restored?.Invoke(id);
            onDone(sold.Count > 0 ? RestoreResult.Restored : RestoreResult.NothingToRestore);
        }

        // Takes a list of its own, because finishing one changes the unfinished.
        void RaiseAll(List<Unfinished> paid)
        {
            foreach (Unfinished open in paid)
                if (listed.ContainsKey(open.Purchase.ProductId)) Raise(open.Purchase);
        }

        void Raise(Purchase purchase)
        {
            if (listed[purchase.ProductId].Kind == ProductKind.OneTime && !sold.Contains(purchase.ProductId)) sold.Add(purchase.ProductId);
            Bought?.Invoke(purchase);
        }

        // The token is random, because a counter would start again beside an old save, which would then take a new purchase for a paid one.
        Purchase Note(string productId, bool paid)
        {
            var purchase = new Purchase(productId, Guid.NewGuid().ToString("N"));
            unfinished.Add(new Unfinished { Purchase = purchase, Paid = paid });
            Remember();
            return purchase;
        }

        void Remember() => memory.Save(string.Join(EntrySeparator.ToString(),
            unfinished.ConvertAll(u => (u.Paid ? PaidWord : WaitWord) + WordSeparator + u.Purchase.ProductId + WordSeparator + u.Purchase.Token)));

        void Recall(string text)
        {
            foreach (string entry in (text ?? "").Split(EntrySeparator))
            {
                string[] words = entry.Split(WordSeparator);
                if (words.Length != 3 || words[0] != PaidWord && words[0] != WaitWord || !LevelRecord.CanHold(words[1]) || words[2].Length == 0) continue;
                if (unfinished.Exists(u => u.Purchase.Token == words[2])) continue;
                unfinished.Add(new Unfinished { Purchase = new Purchase(words[1], words[2]), Paid = words[0] == PaidWord });
            }
        }

        ProductDef Product(string productId) =>
            pricesKnown && productId != null && listed.TryGetValue(productId, out ProductDef product) ? product : null;
    }
}
