using Hidden.Game;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Lets the shop be tried again from the start in the editor; a player's own save is under another key and is not touched.
    public static class ShopTools
    {
        [MenuItem("Hidden/Reset Shop Purchases")]
        public static void ResetPurchases()
        {
            PlayerPrefs.DeleteKey(ShopServices.EditorSaveKey);
            PlayerPrefs.Save();
            Debug.Log("[Hidden] the editor's shop purchases are gone; play mode shows it from the next start");
        }

        // While the game runs it still holds the old wardrobe and would write it back.
        [MenuItem("Hidden/Reset Shop Purchases", true)]
        static bool CanReset() => !EditorApplication.isPlaying;
    }
}
