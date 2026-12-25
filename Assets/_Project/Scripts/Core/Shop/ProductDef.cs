namespace Hidden.Core
{
    // A one-time product is bought once and kept for good; a repeatable one is used up, so it can be bought again and never comes back.
    public enum ProductKind { OneTime, Repeatable }

    // One thing the store sells, whatever it gives in the game.
    public sealed class ProductDef
    {
        public string Id { get; }
        public ProductKind Kind { get; }
        // Shown by the fake store only; a player build asks the real store.
        public string EditorPrice { get; }

        public ProductDef(string id, ProductKind kind, string editorPrice)
        {
            Id = id;
            Kind = kind;
            EditorPrice = editorPrice;
        }
    }
}
