using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The items through the real scene and controller, with simulated fingers.
    public class KitFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int MaxTicks = 4000;
        const int Thumb = 1;
        const int Other = 2;
        static readonly Vector2 Up = new Vector2(0f, 200f);

        GameController controller;
        ActorLayer actors;
        MemoryWardrobeStore store;
        Touchscreen screen;

        public override void Setup()
        {
            base.Setup();
            screen = InputSystem.AddDevice<Touchscreen>();
            Boot("1|money=cash:500,bottle:2,shock:2,take:bottle.shock");
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            base.TearDown();
        }

        void Boot(string saved)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService());
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            actors = Object.FindAnyObjectByType<ActorLayer>();
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
            controller.StartAttempt(Seed);
            controller.Frame(Tick);
        }

        void UntilAGuardIsInReach() =>
            Assert.IsTrue(ScriptedWalk.MeetOfficer(controller, 1, MaxTicks, Tick), "the officer should come within reach");

        void EndTheRun()
        {
            controller.StartAttempt(Seed, 1);
            controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
        }

        [Test]
        public void Aiming_WhileWalking_ThenLettingGo_ThrowsTheBottle()
        {
            Vector2 button = controller.KitHud.ButtonCentre(0);
            BeginTouch(Other, new Vector2(300f, 400f), screen: screen);
            controller.Frame(Tick);
            MoveTouch(Other, new Vector2(300f, 460f), screen: screen);
            BeginTouch(Thumb, button, screen: screen);
            controller.Frame(Tick);
            Vec2 before = controller.Sim.PlayerPosition;
            MoveTouch(Thumb, button + Up, screen: screen);
            controller.Frame(Tick);

            Assert.IsTrue(actors.Thrown.Aiming, "the dots show");
            Assert.IsTrue(controller.Stick.Stick.Active, "and the other thumb still walks");
            Assert.AreNotEqual(before.Y, controller.Sim.PlayerPosition.Y);

            EndTouch(Thumb, button + Up, screen: screen);
            controller.Frame(Tick);

            Assert.IsFalse(actors.Thrown.Aiming);
            Assert.AreEqual(1, controller.Sim.Flights.Count);
            Assert.AreEqual("1", controller.KitHud.CountText(0));
            Assert.AreEqual(1, store.Saves);
            for (int i = 0; i < 120 && controller.Sim.Flights[0].Flying; i++) controller.Frame(Tick);
            controller.Frame(Tick);
            Assert.IsTrue(controller.KitHud.CrashShown);
            Assert.AreEqual("", controller.KitHud.HintText, "nobody is holding a bottle any more");
        }

        [Test]
        public void ComingBackToTheButton_KeepsTheBottle()
        {
            Vector2 button = controller.KitHud.ButtonCentre(0);
            BeginTouch(Thumb, button, screen: screen);
            controller.Frame(Tick);
            MoveTouch(Thumb, button + Up, screen: screen);
            controller.Frame(Tick);
            MoveTouch(Thumb, button, screen: screen);
            controller.Frame(Tick);
            Assert.AreEqual("Let go here to keep it", controller.KitHud.HintText);
            EndTouch(Thumb, button, screen: screen);
            controller.Frame(Tick);

            Assert.AreEqual(0, controller.Sim.Flights.Count);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void AFingerHeldThroughALostLife_ThrowsNothingInTheNextOne()
        {
            StealthSim first = controller.Sim;
            Vector2 button = controller.KitHud.ButtonCentre(0);
            BeginTouch(Thumb, button, screen: screen);
            controller.Frame(Tick);
            MoveTouch(Thumb, button + Up, screen: screen);
            controller.Frame(Tick);
            Assert.IsTrue(controller.Pad.Aiming);
            first.Officers[0].RaiseAlert(first.PlayerPosition);
            for (int i = 0; i < MaxTicks && controller.Sim == first; i++) controller.Frame(Tick);
            Assert.AreNotSame(first, controller.Sim, "the setup needs a lost life");

            EndTouch(Thumb, button + Up, screen: screen);
            controller.Frame(Tick);

            Assert.AreEqual(0, controller.Sim.Flights.Count);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void TheShock_FreezesTheGuard_ShowsIt_AndEnds()
        {
            UntilAGuardIsInReach();
            Assert.AreEqual(new ViewConfig().button, controller.KitHud.RimColour(1), "lit");
            BeginTouch(Thumb, controller.KitHud.ButtonCentre(1), screen: screen);
            controller.Frame(Tick);

            Officer guard = controller.Sim.Officers[0];
            Assert.AreEqual(OfficerState.Frozen, guard.State);
            Assert.AreEqual(FigureClip.Shocked, actors.OfficerClip(0));
            Assert.IsTrue(actors.PieShown(0));
            Color ring = actors.transform.Find("Officer0/Ring").GetComponent<SpriteRenderer>().color;
            Assert.AreEqual(new KitViewConfig().frozen.b, ring.b, 1e-3f, "his ring turns blue");
            Assert.AreEqual("1", controller.KitHud.CountText(1));
            StringAssert.Contains("shock:1", store.Text);
            Assert.IsFalse(actors.transform.Find("OfficerCone0").GetComponent<MeshRenderer>().enabled, "he sees nothing");

            for (int i = 0; i < MaxTicks && guard.Stopped; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsFalse(actors.PieShown(0));
            Assert.IsTrue(actors.transform.Find("OfficerCone0").GetComponent<MeshRenderer>().enabled);
        }

        [Test]
        public void ATapWithNobodyNear_KeepsTheShock_AndSaysWhy()
        {
            Assert.AreEqual(-1, controller.Run.ShockTarget(1), "the setup needs a distant guard");
            BeginTouch(Thumb, controller.KitHud.ButtonCentre(1), screen: screen);
            controller.Frame(Tick);
            Assert.AreEqual("2", controller.KitHud.CountText(1));
            Assert.AreEqual(0, store.Saves);
            StringAssert.Contains("clear line", controller.KitHud.HintText);
            Assert.IsFalse(controller.Stick.Stick.Active);
        }

        [Test]
        public void TheKitScreen_OpensOnlyFromThePanel_AndItsPicksReachTheNextRun()
        {
            controller.OpenKit();
            Assert.IsFalse(controller.KitScreen.IsOpen, "while playing");
            EndTheRun();
            controller.Hud.CaughtKitButton.onClick.Invoke();
            Assert.IsTrue(controller.KitScreen.IsOpen);
            controller.OpenShop();
            Assert.IsFalse(controller.Shop.IsOpen, "one screen at a time");
            StealthSim ended = controller.Sim;
            controller.Hud.CaughtButton.onClick.Invoke();
            Assert.AreSame(ended, controller.Sim, "the panel behind cannot restart");

            controller.KitScreen.ChoiceButton.onClick.Invoke();
            controller.KitScreen.BackButton.onClick.Invoke();
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            controller.Hud.CaughtButton.onClick.Invoke();

            Assert.AreEqual(1, controller.Run.Kit.Count);
            Assert.IsFalse(controller.KitHud.ButtonShown(0), "the bottle stayed at home");
            Assert.IsTrue(controller.KitHud.ButtonShown(1));
        }

        [Test]
        public void TheTopBar_FollowsTheBalance()
        {
            Assert.AreEqual("500", controller.Hud.MoneyLabel.text);
            controller.Save.Earn("test", 1000);
            Assert.AreEqual("1,500", controller.Hud.MoneyLabel.text);
        }

        [Test]
        public void ANewPlayer_HasOneBottle_AndNothingIsSavedYet()
        {
            Boot(null);
            Assert.IsTrue(controller.KitHud.ButtonShown(0));
            Assert.IsFalse(controller.KitHud.ButtonShown(1));
            Assert.AreEqual("1", controller.KitHud.CountText(0));
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void AFrameWithItemsInPlay_DoesNotAllocate()
        {
            UntilAGuardIsInReach();
            controller.Shock(1);
            controller.Run.Throw(0, new Vec2(0f, 0.5f));
            for (int i = 0; i < 10; i++) controller.Advance(Vec2.Zero, Tick);
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++) controller.Advance(Vec2.Zero, Tick);
            });
            Assert.AreEqual(0L, bytes);
        }
    }
}
