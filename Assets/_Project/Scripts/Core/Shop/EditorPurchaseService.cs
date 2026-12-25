using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // A fake store for the editor that sells at the editor price and remembers what it sold until the game is started again.
    public sealed class EditorPurchaseService : IPurchaseService
    {
        readonly Dictionary<string, ProductDef> listed = new Dictionary<string, ProductDef>();
        readonly List<string> sold = new List<string>();
        bool pricesKnown;

        public event Action<string> Bought;
        public event Action<string> Restored;
        public event Action Changed;

        // Passing false acts out a store whose prices arrive late.
        public EditorPurchaseService(bool pricesKnown = true) => this.pricesKnown = pricesKnown;

        public void Init(IReadOnlyList<ProductDef> products)
        {
            listed.Clear();
            foreach (ProductDef product in products) listed[product.Id] = product;
        }

        public void ShowPrices()
        {
            pricesKnown = true;
            Changed?.Invoke();
        }

        public bool CanBuy(string productId) => Product(productId) != null;

        public string Price(string productId) => Product(productId)?.EditorPrice ?? "";

        public void Buy(string productId)
        {
            if (!CanBuy(productId) || sold.Contains(productId)) return;
            // A repeatable product is used up at once, so there is nothing to refuse or restore later.
            if (listed[productId].Kind == ProductKind.OneTime) sold.Add(productId);
            Bought?.Invoke(productId);
        }

        public void Restore(Action<RestoreResult> onDone)
        {
            foreach (string id in sold.ToArray()) Restored?.Invoke(id);
            onDone(sold.Count > 0 ? RestoreResult.Restored : RestoreResult.NothingToRestore);
        }

        ProductDef Product(string productId) =>
            pricesKnown && productId != null && listed.TryGetValue(productId, out ProductDef product) ? product : null;
    }
}
