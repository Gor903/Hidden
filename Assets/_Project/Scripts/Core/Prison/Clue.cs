namespace Hidden.Core
{
    // One true thing about a borrower: how he behaves, or what another prisoner says of him.
    public readonly struct Clue
    {
        public readonly string Key;
        // Who says it, or 0 when the player sees it himself.
        public readonly int Speaker;
        public readonly bool Bad;

        public Clue(string key, int speaker, bool bad)
        {
            Key = key;
            Speaker = speaker;
            Bad = bad;
        }

        public string Text => Speaker == 0 ? Strings.Get(Key) : Strings.Get(Strings.Key.ClueSays, Roster.Name(Speaker), Strings.Get(Key));
    }
}
