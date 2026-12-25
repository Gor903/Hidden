using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The store behind the shop; the shop rules never know which one they talk to.
    public interface IPurchaseService
    {
        // A new purchase: granted and put on.
        event Action<string> Bought;
        // An earlier one-time purchase coming back: granted only.
        event Action<string> Restored;
        // Prices or availability changed.
        event Action Changed;

        void Init(IReadOnlyList<ProductDef> products);
        bool CanBuy(string productId);
        // Empty until the store has answered.
        string Price(string productId);
        void Buy(string productId);
        void Restore(Action<RestoreResult> onDone);
    }
}
