namespace Hidden.Core
{
    // What the game knows about an escape item; its price and numbers are the economy file's.
    public sealed class KitItemDef
    {
        public KitItem Item { get; }
        // Its name in the save and in the economy file, so it never changes.
        public string Id { get; }
        public string NameKey { get; }
        public string InfoKey { get; }
        // Aimed by dragging; the others work at one tap.
        public bool Thrown { get; }

        public KitItemDef(KitItem item, string id, string nameKey, string infoKey, bool thrown)
        {
            Item = item;
            Id = id;
            NameKey = nameKey;
            InfoKey = infoKey;
            Thrown = thrown;
        }
    }
}
