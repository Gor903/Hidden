namespace Hidden.Core
{
    // Where the wardrobe's save text lives; the game keeps it in PlayerPrefs, tests in memory.
    public interface IWardrobeStore
    {
        // Null when nothing was saved yet.
        string Load();
        void Save(string text);
    }
}
