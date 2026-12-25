using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The wardrobe's save text under one PlayerPrefs key, written out at once so a purchase survives a kill.
    public sealed class PrefsWardrobeStore : IWardrobeStore
    {
        readonly string key;

        public PrefsWardrobeStore(string key) => this.key = key;

        public string Load() => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        public void Save(string text)
        {
            PlayerPrefs.SetString(key, text);
            PlayerPrefs.Save();
        }
    }
}
