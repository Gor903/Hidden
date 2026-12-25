namespace Hidden.Core
{
    // One thing the prisoner can wear; an item with no editor price is the free default of its slot.
    public sealed class ItemDef
    {
        public string Id { get; }
        public ItemSlot Slot { get; }
        public string NameKey { get; }
        // Shown by the fake store only; a player build asks the real store.
        public string EditorPrice { get; }
        // The name reads as plural, so "is yours" becomes "are yours".
        public bool Plural { get; }

        public bool Free => EditorPrice == null;
        // The store product is named like the item.
        public string ProductId => Free ? null : Id;

        public ItemDef(string id, ItemSlot slot, string nameKey, string editorPrice, bool plural = false)
        {
            Id = id;
            Slot = slot;
            NameKey = nameKey;
            EditorPrice = editorPrice;
            Plural = plural;
        }
    }
}
