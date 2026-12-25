using System.Collections.Generic;

namespace Hidden.Core
{
    // One tab of the shop: its label and the slot whose items it shows; the screen and its layout take as many as the list holds.
    public sealed class ShopTab
    {
        public static readonly IReadOnlyList<ShopTab> All = new[]
        {
            new ShopTab(Strings.Key.TabSkin, ItemSlot.Skin),
            new ShopTab(Strings.Key.TabClothes, ItemSlot.Outfit),
            new ShopTab(Strings.Key.TabCaps, ItemSlot.Cap),
            new ShopTab(Strings.Key.TabExtras, ItemSlot.Extra),
        };

        public string LabelKey { get; }
        public ItemSlot Slot { get; }

        public ShopTab(string labelKey, ItemSlot slot)
        {
            LabelKey = labelKey;
            Slot = slot;
        }
    }
}
