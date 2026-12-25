using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // A fake store for the editor that sells at the catalogue price and remembers what it sold until the editor restarts.
    public sealed class EditorPurchaseService : IPurchaseService
    {
        readonly HashSet<string> listed = new HashSet<string>();
        readonly List<string> sold = new List<string>();
        bool pricesKnown;

        public event Action<string> Bought;
        public event Action<string> Restored;
        public event Action Changed;

        // Passing false acts out a store whose prices arrive late.
        public EditorPurchaseService(bool pricesKnown = true) => this.pricesKnown = pricesKnown;

        public void Init(IReadOnlyList<string> productIds)
        {
            listed.Clear();
            foreach (string id in productIds) listed.Add(id);
        }

        public void ShowPrices()
        {
            pricesKnown = true;
            Changed?.Invoke();
        }

        public bool CanBuy(string productId) => Item(productId) != null;

        public string Price(string productId) => Item(productId)?.EditorPrice ?? "";

        public void Buy(string productId)
        {
            if (!CanBuy(productId) || sold.Contains(productId)) return;
            sold.Add(productId);
            Bought?.Invoke(productId);
        }

        public void Restore(Action<RestoreResult> onDone)
        {
            foreach (string id in sold.ToArray()) Restored?.Invoke(id);
            onDone(sold.Count > 0 ? RestoreResult.Restored : RestoreResult.NothingToRestore);
        }

        ItemDef Item(string productId)
        {
            if (!pricesKnown || productId == null || !listed.Contains(productId)) return null;
            return Catalogue.TryGet(productId, out ItemDef item) && !item.Free ? item : null;
        }
    }
}
