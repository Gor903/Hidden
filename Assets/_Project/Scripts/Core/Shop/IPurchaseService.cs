using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The store behind the shop; the shop rules never know which one they talk to.
    public interface IPurchaseService
    {
        // Paid for; raised again after every Init until it is finished, so the receiver saves first and finishes after.
        event Action<Purchase> Bought;
        // An earlier one-time purchase coming back: granted only.
        event Action<string> Restored;
        // A purchase that gave nothing, or nothing yet.
        event Action<string, BuyEnd> Stopped;
        // Prices or availability changed.
        event Action Changed;

        void Init(IReadOnlyList<ProductDef> products);
        bool CanBuy(string productId);
        // Bought, but the store has not approved the payment yet.
        bool IsWaiting(string productId);
        // Empty until the store has answered.
        string Price(string productId);
        // A product with an unfinished purchase is not sold again: that purchase is raised once more.
        void Buy(string productId);
        void Finish(Purchase purchase);
        void Restore(Action<RestoreResult> onDone);
    }
}
