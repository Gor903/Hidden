using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Player builds use this until the real store is added, so nothing paid can be got.
    public sealed class NullPurchaseService : IPurchaseService
    {
        public event Action<Purchase> Bought { add { } remove { } }
        public event Action<string> Restored { add { } remove { } }
        public event Action<string, BuyEnd> Stopped { add { } remove { } }
        public event Action Changed { add { } remove { } }

        public void Init(IReadOnlyList<ProductDef> products)
        {
        }

        public bool CanBuy(string productId) => false;

        public bool IsWaiting(string productId) => false;

        public string Price(string productId) => "";

        public void Buy(string productId)
        {
        }

        public void Finish(Purchase purchase)
        {
        }

        public void Restore(Action<RestoreResult> onDone) => onDone(RestoreResult.Failed);
    }
}
