using Hidden.Core;
using Hidden.Game;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Lets the shop be tried again from the start in the editor; a player's own save is under another key and is not touched.
    public static class ShopTools
    {
        const string EditorSource = "editor";
        const int EditorMoney = 1000;

        [MenuItem("Hidden/Reset Purchases and Money")]
        public static void ResetPurchases()
        {
            PlayerPrefs.DeleteKey(ShopServices.EditorSaveKey);
            PlayerPrefs.DeleteKey(EditorDays.Key);
            EditorDays.Offline = false;
            PlayerPrefs.Save();
            Debug.Log("[Hidden] the editor's purchases, money and items are gone; play mode shows it from the next start");
        }

        // While the game runs it still holds the old wardrobe and would write it back.
        [MenuItem("Hidden/Reset Purchases and Money", true)]
        static bool CanReset() => !EditorApplication.isPlaying;

        [MenuItem("Hidden/Next Day")]
        public static void NextDay() => Debug.Log("[Hidden] the editor's day is now " + EditorDays.Next() + (EditorDays.Offline ? ", but No Internet is on and hides it" : ""));

        // Shows what a phone without internet shows, also while the game runs.
        [MenuItem("Hidden/No Internet")]
        public static void ToggleOffline() => EditorDays.Offline = !EditorDays.Offline;

        [MenuItem("Hidden/No Internet", true)]
        static bool MarkOffline()
        {
            Menu.SetChecked("Hidden/No Internet", EditorDays.Offline);
            return true;
        }

        // This assembly is built for the editor only, so no phone build has a way to make money.
        [MenuItem("Hidden/Add 1000 Game Money")]
        public static void AddMoney()
        {
            // The running game holds the save, and would write over a second copy.
            PlayerSave save = EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameController>()?.Save : LoadSave();
            if (save == null || !save.Earn(EditorSource, EditorMoney)) Debug.LogWarning("[Hidden] no money was added");
            else Debug.Log("[Hidden] game money is now " + MoneyText.Of(save.Money));
        }

        static PlayerSave LoadSave()
        {
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>(SceneBuilder.EconomyPath);
            return new PlayerSave(new PrefsWardrobeStore(ShopServices.EditorSaveKey), JsonUtility.FromJson<EconomyDef>(file.text));
        }
    }
}
