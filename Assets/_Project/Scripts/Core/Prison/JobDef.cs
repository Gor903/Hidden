namespace Hidden.Core
{
    // What the game knows about a job; its pay is the economy file's.
    public sealed class JobDef
    {
        // Its name in the save and in the economy file, so it never changes.
        public string Id { get; }
        public string NameKey { get; }
        public string InfoKey { get; }
        // False until its game is built.
        public bool Ready { get; }

        public JobDef(string id, string nameKey, string infoKey, bool ready = false)
        {
            Id = id;
            NameKey = nameKey;
            InfoKey = infoKey;
            Ready = ready;
        }
    }
}
