using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Core
{
    // All shop rules: what is shown, what is worn, what the button does; the screen only draws this.
    public sealed class ShopModel
    {
        readonly PlayerSave save;
        readonly IPurchaseService purchases;
        readonly Wardrobe wardrobe;
        PackDef chosenPack;

        public Look Worn => wardrobe.Worn;
        // The preview: the worn look plus whatever was tried on and not bought.
        public Look Shown { get; private set; }
        public IReadOnlyList<ShopTab> Tabs { get; }
        public ShopTab Tab { get; private set; }
        // Null in the money tab, and in the extras tab when nothing is tried on.
        public ItemDef Selected { get; private set; }
        public string Message { get; private set; } = "";
        public IReadOnlyList<PackDef> Packs => save.Economy.packs;
        // Null on every tab but the money one.
        public PackDef Pack => Tab == ShopTab.Money ? chosenPack : null;
        public int Money => save.Money;
        // False without a store, so nothing should lead to the money tab.
        public bool SellsMoney => Packs.Any(p => purchases.Price(p.id).Length > 0);

        public event Action Changed;
        public event Action WornChanged;
        public event Action<string> Said;

        public ShopModel(PlayerSave save, IPurchaseService purchases, IReadOnlyList<ShopTab> tabs = null)
        {
            Tabs = tabs ?? ShopTab.All;
            this.save = save;
            this.purchases = purchases;
            wardrobe = save.Wardrobe;
            Shown = wardrobe.Worn;
            Tab = Tabs[0];
            Selected = FirstShown(Tab.Slot);
            chosenPack = Packs[0];
            save.Changed += RaiseChanged;
            purchases.Bought += OnBought;
            purchases.Restored += OnRestored;
            purchases.Stopped += OnStopped;
            purchases.Changed += RaiseChanged;
            purchases.Init(Catalogue.Products.Concat(Packs.Select(p => new ProductDef(p.id, ProductKind.Repeatable, p.editorPrice))).ToArray());
        }

        public ShopButton Button
        {
            get
            {
                if (Pack != null) return purchases.CanBuy(Pack.id) && Price(Pack.id).Length > 0 && save.Fits(Pack.money) ? ShopButton.Buy : ShopButton.Hidden;
                if (Selected == null) return ShopButton.Hidden;
                if (!Owns(Selected.Id)) return purchases.CanBuy(Selected.ProductId) && Price(Selected.Id).Length > 0 ? ShopButton.Buy : ShopButton.Hidden;
                if (!Worn.Wears(Selected.Id)) return ShopButton.Use;
                return Selected.Slot == ItemSlot.Skin || Selected.Free ? ShopButton.InUse : ShopButton.TakeOff;
            }
        }

        // Strings key of the line beside the name of the item or pack, or null for none.
        public string Note
        {
            get
            {
                if (Pack != null) return PackNote;
                if (Selected == null) return null;
                if (Owns(Selected.Id)) return Strings.Key.YouOwnThis;
                return Button == ShopButton.Buy ? Strings.Key.OneTimePurchase : Strings.Key.NotAvailableYet;
            }
        }

        string PackNote
        {
            get
            {
                if (Button == ShopButton.Buy) return Strings.Key.ForEscapeItems;
                if (purchases.IsWaiting(Pack.id)) return Strings.Key.WaitingForApproval;
                return Price(Pack.id).Length > 0 && !save.Fits(Pack.money) ? Strings.Key.MoneyFull : Strings.Key.NotAvailableYet;
            }
        }

        public bool Owns(string id) => wardrobe.Owns(id);

        public string Price(string id) =>
            Catalogue.TryGet(id, out ItemDef item) && !item.Free || PackOf(id) != null ? purchases.Price(id) : "";

        public void Open(ShopTab tab = null)
        {
            Shown = Worn;
            SelectTab(tab ?? Tabs[0]);
        }

        public void Close()
        {
            Shown = Worn;
            Message = "";
            RaiseChanged();
        }

        public void SelectTab(ItemSlot slot) => SelectTab(TabOf(slot));

        public void SelectTab(ShopTab tab)
        {
            Tab = tab;
            Selected = FirstShown(tab.Slot);
            chosenPack = Packs[0];
            RaiseChanged();
        }

        // Trying on never saves; a second tap on a tried-on extra takes it back off the preview.
        public void Tap(string id)
        {
            if (!Catalogue.TryGet(id, out ItemDef item)) return;
            if (Tab.Slot != item.Slot) Tab = TabOf(item.Slot);
            if (item.Slot == ItemSlot.Extra && Selected == item && Shown.Wears(id) && !Worn.Wears(id))
            {
                Shown = Shown.Without(item);
                Selected = null;
            }
            else
            {
                Selected = item;
                Shown = Shown.With(item);
            }
            RaiseChanged();
        }

        public void TapPack(string id)
        {
            PackDef pack = PackOf(id);
            if (pack == null) return;
            Tab = ShopTab.Money;
            Selected = null;
            chosenPack = pack;
            RaiseChanged();
        }

        public void Press()
        {
            ItemDef item = Selected;
            switch (Button)
            {
                case ShopButton.Buy:
                    purchases.Buy(Pack != null ? Pack.id : item.ProductId);
                    break;
                case ShopButton.Use:
                    wardrobe.Wear(item.Id);
                    Shown = Shown.With(item);
                    Saved();
                    break;
                case ShopButton.TakeOff:
                    wardrobe.TakeOff(item.Id);
                    Shown = Shown.Without(item);
                    Saved();
                    break;
            }
        }

        public void Restore() => purchases.Restore(OnRestoreDone);

        void OnBought(Purchase purchase)
        {
            PackDef pack = PackOf(purchase.ProductId);
            if (pack != null)
            {
                if (save.PayPack(pack, purchase.Token)) Say(Strings.Get(Strings.Key.MoneyGot, MoneyText.Of(pack.money)));
                purchases.Finish(purchase);
                return;
            }
            // Left unfinished, so a build that knows the product can still give it.
            if (!Catalogue.TryGet(purchase.ProductId, out ItemDef item) || item.Free) return;
            if (Owns(item.Id))
            {
                // It was given before, but that write may have failed.
                save.Write();
                purchases.Finish(purchase);
                return;
            }
            wardrobe.Grant(item.Id);
            wardrobe.Wear(item.Id);
            Shown = Shown.With(item);
            // The store may answer after another item was tapped, and the button must fit what the preview now shows.
            if (item.Slot == Tab.Slot) Selected = item;
            Say(Strings.Get(item.Plural ? Strings.Key.ItemsAreYours : Strings.Key.ItemIsYours, Strings.Get(item.NameKey)));
            Saved();
            purchases.Finish(purchase);
        }

        void OnStopped(string productId, BuyEnd end)
        {
            if (end == BuyEnd.Failed) Say(Strings.Get(Strings.Key.PurchaseFailed));
            else if (end == BuyEnd.Waiting) Say(Strings.Get(Strings.Key.WaitingForApproval));
            RaiseChanged();
        }

        // An earlier purchase is only given back: the player decides what to put on.
        void OnRestored(string productId)
        {
            if (!Catalogue.TryGet(productId, out ItemDef item) || item.Free || !wardrobe.Grant(item.Id)) return;
            save.Write();
            RaiseChanged();
        }

        void OnRestoreDone(RestoreResult result)
        {
            string key = result == RestoreResult.Restored ? Strings.Key.PurchasesRestored
                : result == RestoreResult.NothingToRestore ? Strings.Key.NothingToRestore : Strings.Key.StoreUnreachable;
            Say(Strings.Get(key));
            RaiseChanged();
        }

        void Say(string text)
        {
            Message = text;
            Said?.Invoke(text);
        }

        void Saved()
        {
            save.Write();
            WornChanged?.Invoke();
            RaiseChanged();
        }

        ItemDef FirstShown(ItemSlot? slot) => slot == ItemSlot.Extra ? Shown.Extras.FirstOrDefault() : slot.HasValue ? Shown.In(slot.Value) : null;

        PackDef PackOf(string id) => Packs.FirstOrDefault(p => p.id == id);

        ShopTab TabOf(ItemSlot slot) => Tabs.FirstOrDefault(t => t.Slot == slot) ?? Tab;

        void RaiseChanged() => Changed?.Invoke();
    }
}
