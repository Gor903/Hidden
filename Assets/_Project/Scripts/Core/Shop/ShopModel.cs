using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Core
{
    // All shop rules: what is shown, what is worn, what the button does; the screen only draws this.
    public sealed class ShopModel
    {
        readonly IWardrobeStore store;
        readonly IPurchaseService purchases;
        readonly Wardrobe wardrobe;

        public Look Worn => wardrobe.Worn;
        // The preview: the worn look plus whatever was tried on and not bought.
        public Look Shown { get; private set; }
        public IReadOnlyList<ShopTab> Tabs { get; }
        public ShopTab Tab { get; private set; }
        // Null only in the extras tab, when nothing is tried on.
        public ItemDef Selected { get; private set; }
        public string Message { get; private set; } = "";

        public event Action Changed;
        public event Action WornChanged;
        public event Action<string> Said;

        public ShopModel(IWardrobeStore store, IPurchaseService purchases, IReadOnlyList<ShopTab> tabs = null)
        {
            Tabs = tabs ?? ShopTab.All;
            this.store = store;
            this.purchases = purchases;
            wardrobe = Wardrobe.Load(store.Load());
            Shown = wardrobe.Worn;
            Tab = Tabs[0];
            Selected = FirstShown(Tab.Slot);
            purchases.Bought += OnBought;
            purchases.Restored += OnRestored;
            purchases.Changed += RaiseChanged;
            purchases.Init(Catalogue.Products);
        }

        public ShopButton Button
        {
            get
            {
                if (Selected == null) return ShopButton.Hidden;
                if (!Owns(Selected.Id)) return purchases.CanBuy(Selected.ProductId) && Price(Selected.Id).Length > 0 ? ShopButton.Buy : ShopButton.Hidden;
                if (!Worn.Wears(Selected.Id)) return ShopButton.Use;
                return Selected.Slot == ItemSlot.Skin || Selected.Free ? ShopButton.InUse : ShopButton.TakeOff;
            }
        }

        // Strings key of the line under the item name, or null for none.
        public string Note
        {
            get
            {
                if (Selected == null) return null;
                if (Owns(Selected.Id)) return Strings.Key.YouOwnThis;
                return Button == ShopButton.Buy ? Strings.Key.OneTimePurchase : Strings.Key.NotAvailableYet;
            }
        }

        public bool Owns(string id) => wardrobe.Owns(id);

        public string Price(string id) => Catalogue.TryGet(id, out ItemDef item) && !item.Free ? purchases.Price(item.ProductId) : "";

        public void Open()
        {
            Shown = Worn;
            SelectTab(Tabs[0]);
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

        public void Press()
        {
            ItemDef item = Selected;
            switch (Button)
            {
                case ShopButton.Buy:
                    purchases.Buy(item.ProductId);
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

        void OnBought(string productId)
        {
            if (!Catalogue.TryGet(productId, out ItemDef item) || item.Free) return;
            wardrobe.Grant(item.Id);
            wardrobe.Wear(item.Id);
            Shown = Shown.With(item);
            // The store may answer after another item was tapped, and the button must fit what the preview now shows.
            if (item.Slot == Tab.Slot) Selected = item;
            Say(Strings.Get(item.Plural ? Strings.Key.ItemsAreYours : Strings.Key.ItemIsYours, Strings.Get(item.NameKey)));
            Saved();
        }

        // An earlier purchase is only given back: the player decides what to put on.
        void OnRestored(string productId)
        {
            if (!Catalogue.TryGet(productId, out ItemDef item) || item.Free || !wardrobe.Grant(item.Id)) return;
            store.Save(wardrobe.Save());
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
            store.Save(wardrobe.Save());
            WornChanged?.Invoke();
            RaiseChanged();
        }

        ItemDef FirstShown(ItemSlot slot) => slot == ItemSlot.Extra ? Shown.Extras.FirstOrDefault() : Shown.In(slot);

        ShopTab TabOf(ItemSlot slot) => Tabs.FirstOrDefault(t => t.Slot == slot) ?? Tab;

        void RaiseChanged() => Changed?.Invoke();
    }
}
