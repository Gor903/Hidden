namespace Hidden.Core
{
    // Edit mode and tests use this, so they never read or change the player's own look.
    public sealed class MemoryWardrobeStore : IWardrobeStore
    {
        public string Text;
        public int Saves;

        public string Load() => Text;

        public void Save(string text)
        {
            Text = text;
            Saves++;
        }
    }
}
