using System.Reflection;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // Escape, the level list, the items a level needs and the way back, on the real scene.
    public class LevelsFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int MaxTicks = 6000;
        const string ThreeWon = "|levels=level01,level02,level03";

        GameController controller;
        LevelsScreen list;
        MemoryWardrobeStore store;

        [TearDown]
        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            base.TearDown();
        }

        void Boot(string saved, IPurchaseService purchases = null)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, purchases ?? new EditorPurchaseService());
            GameController.SeedOverride = Seed;
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
            controller.GoHome();
            list = controller.Home.Levels;
            controller.Home.Screen.EscapeButton.onClick.Invoke();
            Assert.IsTrue(list.IsOpen);
        }

        void LoseTheRun()
        {
            for (int life = 0; life < MaxTicks && !controller.Run.Over; life++)
            {
                if (controller.Sim.Outcome == Outcome.Playing) controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
                controller.Advance(Vec2.Zero, Tick);
            }
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
        }

        [Test]
        public void ANewPlayer_SeesFourLevels_AndCanPlayOnlyTheFirst()
        {
            Boot("1|money=cash:0");
            Assert.AreEqual(4, list.Count);
            for (int i = 0; i < 4; i++) Assert.AreEqual(i == 0, list.PlayButton(i).gameObject.activeSelf, "level " + (i + 1));
            Assert.AreEqual("No items needed", list.LineText(0));
            Assert.AreEqual("Escape from level 1 first", list.LineText(1));
            Assert.AreEqual(3, list.RewardsShown(0));
            Assert.AreEqual(0, list.RewardsShown(1));
            Assert.IsFalse(list.BuyButton(3).gameObject.activeSelf);
        }

        [Test]
        public void Play_StartsThatLevel_WithItsNumber()
        {
            Boot("1|money=cash:0|levels=level01.unseen.fast");
            Assert.AreEqual(1, list.RewardsShown(0));
            list.PlayButton(1).onClick.Invoke();
            Assert.IsFalse(controller.Home.IsOpen || list.IsOpen);
            Assert.AreEqual(1, controller.LevelIndex);
            Assert.AreEqual("Level 2", controller.Hud.LevelText);
        }

        [Test]
        public void TheFourth_ShowsWhatIsMissing_AndBuyingItOpensPlay()
        {
            Boot("1|money=cash:60,bottle:2" + ThreeWon);
            Assert.AreEqual("You have 2", list.OwnedText(3, 0));
            Assert.AreEqual("You have 0", list.OwnedText(3, 1));
            Assert.AreNotEqual(list.OwnedColour(3, 0), list.OwnedColour(3, 1));
            Assert.AreEqual("50", list.PriceText(3));
            Assert.IsFalse(list.PlayButton(3).gameObject.activeSelf);

            list.BuyButton(3).onClick.Invoke();

            Assert.AreEqual(10, controller.Save.Money);
            Assert.IsFalse(list.BuyButton(3).gameObject.activeSelf || list.EarnButton(3).gameObject.activeSelf);
            list.PlayButton(3).onClick.Invoke();
            Assert.AreEqual(2, controller.Run.Kit.Count);
            Assert.AreEqual(1, controller.Run.Kit.Left(0));
        }

        [Test]
        public void WithTooLittleMoney_BuyIsOff_AndEarnMoneyOpensTheJobs_AndComesBack()
        {
            Boot("1|money=cash:10" + ThreeWon);
            Assert.IsFalse(list.BuyButton(3).interactable);
            list.EarnButton(3).onClick.Invoke();
            Assert.IsTrue(controller.Home.Jobs.IsOpen);
            Assert.IsFalse(list.IsOpen);
            controller.Home.Jobs.BackButton.onClick.Invoke();
            Assert.IsTrue(list.IsOpen);
            list.BackButton.onClick.Invoke();
            Assert.IsFalse(controller.Home.Blocked);
        }

        [Test]
        public void TooPoor_GetMoneyOpensTheMoneyTab_BuyingComesBack_AndBuyWorks()
        {
            Boot("1|money=cash:10" + ThreeWon);
            Assert.IsTrue(list.GetMoneyButton(3).gameObject.activeSelf);
            Assert.IsFalse(list.BuyButton(3).interactable);

            list.GetMoneyButton(3).onClick.Invoke();

            Assert.IsFalse(list.IsOpen);
            Assert.IsTrue(controller.Shop.IsOpen);
            Assert.AreSame(ShopTab.Money, controller.ShopModel.Tab);
            controller.Shop.ActionButton.onClick.Invoke();
            controller.Shop.BackButton.onClick.Invoke();

            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(list.IsOpen);
            Assert.AreEqual(10 + controller.ShopModel.Pack.money, controller.Save.Money);
            Assert.IsTrue(list.BuyButton(3).interactable);
            Assert.IsFalse(list.GetMoneyButton(3).gameObject.activeSelf, "no longer too poor");
            list.BuyButton(3).onClick.Invoke();
            Assert.IsFalse(list.BuyButton(3).gameObject.activeSelf);
        }

        [Test]
        public void WithEnoughMoney_TheCardHasNoGetMoney()
        {
            Boot("1|money=cash:60,bottle:2" + ThreeWon);
            Assert.IsTrue(list.BuyButton(3).interactable);
            Assert.IsFalse(list.GetMoneyButton(3).gameObject.activeSelf);
            Assert.IsTrue(list.EarnButton(3).gameObject.activeSelf);
        }

        [Test]
        public void WithoutAStore_NeitherWayToMoneyIsShown()
        {
            Boot("1|money=cash:10" + ThreeWon, new NullPurchaseService());
            Assert.IsFalse(list.GetMoneyButton(3).gameObject.activeSelf);
            Assert.IsTrue(list.EarnButton(3).gameObject.activeSelf);
            Assert.IsFalse(controller.ShopModel.SellsMoney);
        }

        [Test]
        public void TheBackKeyThatClosesTheShop_LeavesTheListOpen()
        {
            Boot("1|money=cash:10" + ThreeWon);
            list.GetMoneyButton(3).onClick.Invoke();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.escapeKey);
            Frame(controller.Shop);
            Assert.IsTrue(list.IsOpen);
            Frame(list);
            Assert.IsTrue(list.IsOpen, "the same press");
        }

        [Test]
        public void ALoanThatFellDueWhileHeEarned_IsPaidBeforeTheListComesBack()
        {
            Boot("1|money=cash:10" + ThreeWon + "|loan=who:nico,lent:50,back:60,left:1,pays:1");
            list.EarnButton(3).onClick.Invoke();
            controller.Save.FinishJob(JobCatalogue.Laundry);
            controller.Home.Jobs.BackButton.onClick.Invoke();
            Assert.IsTrue(controller.Home.Outcome.IsOpen);
            Assert.IsFalse(list.IsOpen);
            controller.Home.Outcome.OkButton.onClick.Invoke();
            Assert.IsFalse(controller.Home.Outcome.IsOpen);
            Assert.IsTrue(list.IsOpen);
            Assert.AreEqual(90, controller.Save.Money);
            Assert.IsTrue(list.BuyButton(3).interactable);
        }

        [Test]
        public void TheBackKeyThatClosesTheJobs_LeavesTheListOpen()
        {
            Boot("1|money=cash:10" + ThreeWon);
            list.EarnButton(3).onClick.Invoke();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.escapeKey);
            Frame(controller.Home.Jobs);
            Assert.IsTrue(list.IsOpen);
            Frame(list);
            Assert.IsTrue(list.IsOpen, "the same press");
        }

        // Runs a screen's own frame, which the editor does not do.
        static void Frame(MonoBehaviour screen) =>
            screen.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(screen, null);

        [Test]
        public void TryAgain_WithoutTheItems_LeadsToTheList_AndWithThemStartsAgain()
        {
            Boot("1|money=cash:0,bottle:2,jammer:1" + ThreeWon);
            list.PlayButton(3).onClick.Invoke();
            controller.Tap(1);
            Assert.AreEqual(0, controller.Save.Owned(KitItem.Jammer), "paid at its first use");
            LoseTheRun();
            controller.Hud.CaughtButton.onClick.Invoke();
            Assert.IsTrue(controller.Home.IsOpen && list.IsOpen);
            Assert.IsNull(controller.Sim);

            Boot("1|money=cash:0,bottle:1,jammer:1" + ThreeWon);
            list.PlayButton(3).onClick.Invoke();
            LoseTheRun();
            controller.Hud.CaughtButton.onClick.Invoke();
            Assert.IsNotNull(controller.Sim, "nothing was used, so nothing is missing");
            Assert.AreEqual(3, controller.LevelIndex);
        }

        [Test]
        public void AWin_OpensTheNextLevel_InTheList()
        {
            Boot("1|money=cash:0");
            list.PlayButton(0).onClick.Invoke();
            Assert.IsTrue(ScriptedWalk.WalkTo(controller, controller.Level.Map.Exits[0], MaxTicks, Tick));
            for (int i = 0; i < MaxTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);
            controller.Escaped.BackButton.onClick.Invoke();
            controller.Home.Screen.EscapeButton.onClick.Invoke();
            Assert.IsTrue(list.PlayButton(1).gameObject.activeSelf);
        }

        [Test]
        public void AThing_IsNamedOnItsLevel()
        {
            Boot("1|money=cash:0" + ThreeWon + "|help=who:nico,what:radio,where:level03,pay:40,found:0");
            Assert.AreEqual("Nico's radio is here", list.LineText(2));
        }

        [Test]
        public void AnOldRequestOnLevelFour_IsShownOnLevelThree()
        {
            Boot("1|money=cash:0" + ThreeWon + "|help=who:nico,what:radio,where:level04,pay:40,found:0");
            Assert.AreEqual("Nico's radio is here", list.LineText(2));
            Assert.AreEqual("You can't win this one without these items", list.LineText(3));
            Assert.AreEqual("Find Nico's radio on level 3, then escape with it", controller.Home.Screen.HintText);
        }

        [Test]
        public void LevelFour_SaysBottleThenJammer_UntilItIsWon()
        {
            for (int visit = 0; visit < 2; visit++)
            {
                Boot("1|money=cash:0,bottle:1,jammer:1" + ThreeWon);
                list.PlayButton(3).onClick.Invoke();
                Assert.AreEqual("Throw the bottle to move the guard", controller.KitHud.HintText);
                AdvancePastAHint();
                Assert.AreEqual("Switch the cameras off with the jammer", controller.KitHud.HintText);
                AdvancePastAHint();
                Assert.AreEqual("", controller.KitHud.HintText, "stealing is not taught here");
            }

            Boot("1|money=cash:0,bottle:1,jammer:1" + ThreeWon + ",level04");
            list.PlayButton(3).onClick.Invoke();
            Assert.AreEqual("", controller.KitHud.HintText);
        }

        void AdvancePastAHint()
        {
            int ticks = Mathf.CeilToInt(new KitViewConfig().hintSeconds / Tick) + 2;
            for (int i = 0; i < ticks; i++) controller.Advance(Vec2.Zero, Tick);
        }

        [Test]
        public void TheStartHint_IsBigEnough_OnBothScreens()
        {
            Boot("1|money=cash:0,bottle:1,jammer:1" + ThreeWon);
            list.PlayButton(3).onClick.Invoke();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            foreach (int height in new[] { 2400, 1920 })
            {
                controller.UseFixedScreen(1080, height);
                controller.Frame(Tick);
                Assert.AreEqual(48f, controller.KitHud.Hint.fontSize * canvas.scaleFactor, 1f, "height " + height);
                Assert.GreaterOrEqual(controller.KitHud.Hint.resizeTextMinSize * canvas.scaleFactor, 36f);
            }
        }
    }
}
