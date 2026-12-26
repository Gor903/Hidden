using System;
using Hidden.Core;
using Hidden.Game;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hidden.Editor
{
    // Lets the shop, the letters and the loans be tried again from the start in the editor; a player's own save is under another key and is not touched.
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

        // Marks every level but the last as won without paying anything; a running game shows it the next time the list opens.
        [MenuItem("Hidden/Open All Levels")]
        public static void OpenAllLevels()
        {
            PlayerSave save = EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameController>()?.Save : LoadSave();
            if (save == null)
            {
                Debug.LogWarning("[Hidden] no level was opened");
                return;
            }
            // The last one stays unwon, so its first win can be tried too.
            string[] ids = Array.ConvertAll(LevelBuilder.All(), level => level.id);
            Array.Resize(ref ids, ids.Length - 1);
            save.MarkWon(ids);
            Debug.Log("[Hidden] every level is open");
        }

        [MenuItem("Hidden/Letters/Small Job")]
        public static void AskForAJob() => Raise(LetterKind.Job, true, "for a small job");

        [MenuItem("Hidden/Letters/Help")]
        public static void AskForHelp() => Raise(LetterKind.Help, true, "for help");

        [MenuItem("Hidden/Letters/Loan, He Will Pay")]
        public static void AskForALoanThatIsPaid() => Raise(LetterKind.Loan, true, "to borrow, and he will pay");

        [MenuItem("Hidden/Letters/Loan, He Will Lie")]
        public static void AskForALoanThatIsLied() => Raise(LetterKind.Loan, false, "to borrow, and he will lie");

        [MenuItem("Hidden/Letters/Small Job", true)]
        [MenuItem("Hidden/Letters/Help", true)]
        [MenuItem("Hidden/Letters/Loan, He Will Pay", true)]
        [MenuItem("Hidden/Letters/Loan, He Will Lie", true)]
        static bool CanAsk() => AtHome() != null;

        // Counts the loan down by one finished job, which also pays that job.
        [MenuItem("Hidden/Finish the Loan's Wait")]
        public static void FinishTheLoansWait()
        {
            PlayerSave save = Object.FindAnyObjectByType<GameController>().Save;
            int before = save.Money;
            while (save.Loan.Active && !save.Loan.Due) save.FinishJob(JobCatalogue.Laundry);
            Debug.Log("[Hidden] the loan is due; the laundry jobs done for it paid " + (save.Money - before));
        }

        [MenuItem("Hidden/Finish the Loan's Wait", true)]
        static bool CanFinishTheWait()
        {
            GameController game = AtHome();
            return game != null && game.Save.Loan.Active && !game.Save.Loan.Due;
        }

        // Counts as a win of that level, which also pays what a win pays for the loan; he is taken home with the thing.
        [MenuItem("Hidden/Find the Thing")]
        public static void FindTheThing()
        {
            var game = Object.FindAnyObjectByType<GameController>();
            game.Save.Win(game.Save.Help.Level, 0, new string[0], true);
            game.GoHome();
            Debug.Log("[Hidden] the " + ThingCatalogue.Name(game.Save.Help.Thing) + " is found, and " + game.Save.Help.Level + " counts as won");
        }

        [MenuItem("Hidden/Find the Thing", true)]
        static bool CanFindTheThing()
        {
            GameController game = AtHome();
            return game != null && game.Save.Help.Active && !game.Save.Help.Found;
        }

        // The game while it runs with the prison open, or null.
        static GameController AtHome()
        {
            if (!EditorApplication.isPlaying) return null;
            var game = Object.FindAnyObjectByType<GameController>();
            return game != null && game.Home != null && game.Home.IsOpen ? game : null;
        }

        // The first prisoner who can ask for it, among those not asking already; the others keep their bubbles.
        static void Raise(LetterKind kind, bool pays, string what)
        {
            PrisonSim sim = AtHome().Home.Sim;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                if (sim.Letters.Open(room) || !sim.Letters.Ask(room, kind, pays)) continue;
                Debug.Log("[Hidden] " + Roster.Name(room) + " now asks " + what);
                return;
            }
            Debug.LogWarning("[Hidden] nobody can ask " + what + " now");
        }

        static PlayerSave LoadSave()
        {
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>(SceneBuilder.EconomyPath);
            return new PlayerSave(new PrefsWardrobeStore(ShopServices.EditorSaveKey), JsonUtility.FromJson<EconomyDef>(file.text));
        }
    }
}
