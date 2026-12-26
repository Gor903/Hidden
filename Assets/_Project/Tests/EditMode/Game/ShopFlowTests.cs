using System.Reflection;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The way from an end-of-run panel into the shop and back, through the real scene and controller; input is a test device.
    public class ShopFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int MaxTicks = 4000;

        GameController controller;
        ActorLayer actors;
        MemoryWardrobeStore store;

        public override void Setup()
        {
            base.Setup();
            store = new MemoryWardrobeStore();
            Boot(new EditorPurchaseService());
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            base.TearDown();
        }

        void Boot(IPurchaseService purchases)
        {
            ShopServices.Override = () => new ShopServices(store, purchases);
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            actors = Object.FindAnyObjectByType<ActorLayer>();
            Assert.IsNotNull(controller.Shop, "the controller has no shop");
            controller.UseFixedScreen(1080, 1920);
            controller.Boot();
            controller.StartAttempt(Seed, 1);
        }

        void UntilOver()
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Run.Over; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Run.Over, "the officer should end the run");
        }

        void UntilThePanel()
        {
            UntilOver();
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
        }

        SpriteRenderer Worn(string layer) => actors.transform.Find("Player/Figure/" + layer).GetComponent<SpriteRenderer>();

        [Test]
        public void OpenShop_MidLevel_DoesNothing()
        {
            controller.OpenShop();
            controller.Hud.CaughtShopButton.onClick.Invoke();
            Assert.IsFalse(controller.Shop.IsOpen, "while playing");

            UntilOver();
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf, "the setup needs the wait before the panel");
            controller.OpenShop();
            Assert.IsFalse(controller.Shop.IsOpen, "between the end of the run and the panel");

            UntilThePanel();
            controller.Hud.CaughtShopButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);
        }

        [Test]
        public void ANewAttempt_ClosesTheWayInAgain()
        {
            UntilThePanel();
            controller.StartAttempt(Seed, 1);

            controller.OpenShop();

            Assert.IsFalse(controller.Shop.IsOpen);
        }

        [Test]
        public void Back_ReturnsToTheSamePanel()
        {
            UntilThePanel();
            StealthSim sim = controller.Sim;
            controller.OpenShop();
            Assert.IsTrue(controller.Shop.IsOpen);

            controller.Shop.BackButton.onClick.Invoke();
            controller.Frame(Tick);

            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            Assert.AreSame(sim, controller.Sim, "leaving the shop starts nothing");
            controller.Hud.CaughtButton.onClick.Invoke();
            Assert.AreNotSame(sim, controller.Sim, "and Try again still works");
        }

        [Test]
        public void Buying_ShowsInTheLevel_AfterLeaving()
        {
            UntilThePanel();
            controller.OpenShop();
            controller.ShopModel.Tap("extra_gold_chain");
            controller.Shop.ActionButton.onClick.Invoke();
            controller.Shop.Close();

            Assert.IsTrue(Worn("Chest").enabled, "on the figure behind the panel");
            controller.Restart();
            Assert.IsTrue(Worn("Chest").enabled, "and in the next level");

            Boot(new EditorPurchaseService());
            Assert.IsTrue(Worn("Chest").enabled, "and after the game starts again");
        }

        [Test]
        public void ATryOn_NeverReachesTheLevelOrTheSave()
        {
            UntilThePanel();
            controller.OpenShop();
            controller.ShopModel.Tap("cap_red");
            controller.ShopModel.Tap("outfit_ninja");
            Assert.IsFalse(Worn("Crown").enabled);

            controller.Shop.Close();
            controller.Restart();

            Assert.IsFalse(Worn("Crown").enabled);
            StringAssert.StartsWith("outfit_classic", Worn("Torso").sprite.name);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void WhileTheShopIsOpen_TimeStands_AndTheStickIsNotRead()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            controller.Shop.Open();
            Assert.IsTrue(controller.Shop.IsOpen);
            float before = controller.Sim.Elapsed;

            BeginTouch(1, new Vector2(300f, 300f), screen: screen);
            for (int i = 0; i < 10; i++) controller.Frame(Tick);
            Assert.AreEqual(before, controller.Sim.Elapsed);
            Assert.IsFalse(controller.Stick.Stick.Active);

            controller.Shop.Close();
            for (int i = 0; i < 10; i++) controller.Frame(Tick);
            Assert.Greater(controller.Sim.Elapsed, before, "time runs again");
        }

        [Test]
        public void ThePanelBehind_CannotRestartTheGame()
        {
            UntilThePanel();
            StealthSim sim = controller.Sim;
            controller.OpenShop();

            controller.Hud.CaughtButton.onClick.Invoke();

            Assert.AreSame(sim, controller.Sim);
            Assert.IsTrue(controller.Shop.IsOpen);
        }

        [Test]
        public void APurchaseLeftOpenInOneBoot_IsInTheWalletAfterTheNext_AndOnlyOnce()
        {
            var memory = new MemoryWardrobeStore();
            Boot(new EditorPurchaseService(true, memory, () => StoreAnswer.ClosesBeforePaying));
            UntilThePanel();
            controller.Hud.CaughtShopButton.onClick.Invoke();
            controller.ShopModel.SelectTab(ShopTab.Money);
            int before = controller.Save.Money;
            int pack = controller.ShopModel.Pack.money;
            controller.ShopModel.Press();
            Assert.AreEqual(before, controller.Save.Money, "the game closed before the store paid");

            Boot(new EditorPurchaseService(true, memory));
            Assert.AreEqual(before + pack, controller.Save.Money);

            Boot(new EditorPurchaseService(true, memory));
            Assert.AreEqual(before + pack, controller.Save.Money, "paid once");
        }

        [Test]
        public void Escape_ClosesTheShop_AndDoesNothingElse()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            UntilThePanel();
            StealthSim sim = controller.Sim;
            controller.OpenShop();
            Assert.IsTrue(controller.Shop.IsOpen);
            controller.ShopModel.Tap("cap_red");

            Press(keyboard.escapeKey);
            typeof(ShopScreen).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller.Shop, null);

            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            Assert.AreSame(sim, controller.Sim);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void WithoutAStore_NothingIsEverGranted()
        {
            Boot(new NullPurchaseService());
            UntilThePanel();
            controller.OpenShop();
            Assert.IsTrue(controller.Shop.IsOpen);

            foreach (ItemDef item in Catalogue.Items)
            {
                controller.ShopModel.Tap(item.Id);
                controller.ShopModel.Press();
            }
            controller.ShopModel.Restore();

            Assert.AreEqual(Look.Default, controller.ShopModel.Worn);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void OutOfPlayMode_NothingIsReadFromOrSavedToThePlayersPrefs()
        {
            ShopServices.Override = null;

            Assert.IsInstanceOf<MemoryWardrobeStore>(ShopServices.Create().Store);
        }

        [Test]
        public void OutOfPlayMode_NoDayIsKnown_SoNoJobCountEverStartsOver()
        {
            ShopServices.Override = null;

            Assert.IsNull(ShopServices.Create().Days.Today);
        }

        [Test]
        public void TheEditorsDay_IsOneUntilTheMenuMovesIt()
        {
            bool had = PlayerPrefs.HasKey(EditorDays.Key);
            int before = PlayerPrefs.GetInt(EditorDays.Key);
            try
            {
                PlayerPrefs.DeleteKey(EditorDays.Key);
                Assert.AreEqual(1, new EditorDays().Today);

                EditorDays.Next();
                EditorDays.Next();

                Assert.AreEqual(3, new EditorDays().Today);
            }
            finally
            {
                if (had) PlayerPrefs.SetInt(EditorDays.Key, before);
                else PlayerPrefs.DeleteKey(EditorDays.Key);
            }
        }

        [Test]
        public void TheEditorsSave_IsNotAPlayersSave()
        {
            Assert.AreNotEqual(ShopServices.PlayerSaveKey, ShopServices.EditorSaveKey);
        }
    }
}
