using System.Collections.Generic;

namespace Hidden.Core
{
    // One tab of the shop: its label and the slot whose items it shows; the screen and its layout take as many as the list holds.
    public sealed class ShopTab
    {
        // Above the list, because static fields are made in order; it sells packs, so it has no slot.
        public static readonly ShopTab Money = new ShopTab(Strings.Key.TabMoney, null);

        public static readonly IReadOnlyList<ShopTab> All = new[]
        {
            new ShopTab(Strings.Key.TabSkin, ItemSlot.Skin),
            new ShopTab(Strings.Key.TabClothes, ItemSlot.Outfit),
            new ShopTab(Strings.Key.TabCaps, ItemSlot.Cap),
            new ShopTab(Strings.Key.TabExtras, ItemSlot.Extra),
            Money,
        };

        public string LabelKey { get; }
        // Null when the tab shows no clothes.
        public ItemSlot? Slot { get; }

        public ShopTab(string labelKey, ItemSlot? slot)
        {
            LabelKey = labelKey;
            Slot = slot;
        }
    }
}
