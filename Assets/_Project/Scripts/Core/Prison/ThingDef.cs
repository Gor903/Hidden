namespace Hidden.Core
{
    // Something a prisoner misses.
    public sealed class ThingDef
    {
        // Its name in the save and of its drawing, so it never changes.
        public string Id { get; }
        // The word that goes into the middle of a sentence.
        public string NameKey { get; }

        public ThingDef(string id, string nameKey)
        {
            Id = id;
            NameKey = nameKey;
        }
    }
}
