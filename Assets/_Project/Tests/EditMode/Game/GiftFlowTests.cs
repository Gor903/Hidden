using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The daily gift through the real scene and controller; input is a test device and time is the test's own.
    public class GiftFlowTests : InputTestFixture
    {
        const float Tick = 1f / 60f;
        const float HomeTick = 0.05f;
        const int MaxTicks = 4000;
        const int Frames = 100;
        const float WalkPush = 0.5f;
        const float StepAway = 1f;
        const float Later = 10f;
        const string Start = "1|money=cash:40";
        const string ReadyOnDayTwo = "1|money=cash:40|gift=day:1";
        const string TakenOnDayTwo = "1|money=cash:40|gift=day:2,next:1";

        sealed class Days : IDaySource
        {
            public int? Today { get; set; }
        }

        GameController controller;
        HomeController home;
        Days days;
        float grace;
        Touchscreen screen;

        public override void Setup()
        {
            base.Setup();
            screen = InputSystem.AddDevice<Touchscreen>();
            grace = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).prison.giftGraceSeconds;
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            base.TearDown();
        }

        void Boot(string saved, int? today)
        {
            days = new Days { Today = today };
            var store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService(), days);
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
            home = controller.Home;
            controller.GoHome();
        }

        void Rest(float seconds)
        {
            for (float t = 0f; t < seconds; t += HomeTick) controller.HomeAdvance(Vec2.Zero, HomeTick);
        }

        // Straight at the bed's wall, one stick push at a time; true once the gift's screen is open.
        bool WalkToTheBed()
        {
            for (int i = 0; i < MaxTicks && !home.Gift.IsOpen; i++) controller.HomeAdvance(new Vec2(-WalkPush, 0f), HomeTick);
            return home.Gift.IsOpen;
        }

        void StepAwayFromTheBed()
        {
            for (float t = 0f; t < StepAway; t += HomeTick) controller.HomeAdvance(new Vec2(WalkPush, 0f), HomeTick);
        }

        void TakeAndClose()
        {
            home.Gift.TakeButton.onClick.Invoke();
            home.Gift.Step(Later);
            home.Gift.TakeButton.onClick.Invoke();
        }

        [Test]
        public void TheEnvelope_WaitsForTheGrace_BeforeSayingNoInternet()
        {
            Boot(Start, null);
            Assert.IsFalse(home.View.GiftShown);

            Rest(grace - 0.5f);
            Assert.IsFalse(home.View.GiftShown, "the day may still be on its way");

            Rest(1f);
            Assert.IsTrue(home.View.GiftShown, "the day cannot be known");
            Assert.IsTrue(WalkToTheBed());
            Assert.IsTrue(home.Gift.ConnectShown);
            Assert.IsFalse(home.Gift.TakeButton.interactable);
        }

        [Test]
        public void WalkingToTheBed_OpensTheGift_AndTakingPays()
        {
            Boot(ReadyOnDayTwo, 2);
            Assert.IsTrue(home.View.GiftShown);
            Assert.IsFalse(home.Gift.IsOpen, "the start is away from the bed");

            Assert.IsTrue(WalkToTheBed());
            Assert.AreEqual(PrisonState.AtBed, home.Sim.State);
            home.Gift.TakeButton.onClick.Invoke();

            Assert.AreEqual(40 + controller.Save.Economy.dailyGift[0], controller.Save.Money);
        }

        [Test]
        public void AfterTaking_TheBedDoesNothing_UntilTheNextDay()
        {
            Boot(ReadyOnDayTwo, 2);
            Assert.IsTrue(WalkToTheBed());

            TakeAndClose();

            Assert.IsFalse(home.Gift.IsOpen);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.IsFalse(home.View.GiftShown, "nothing waits on the bed");
            StepAwayFromTheBed();
            Assert.IsFalse(WalkToTheBed(), "the bed is only a wall today");

            days.Today = 3;
            controller.HomeAdvance(Vec2.Zero, HomeTick);
            Assert.IsTrue(home.View.GiftShown);
            Assert.IsTrue(WalkToTheBed());
        }

        [Test]
        public void ClosingWithoutTaking_KeepsTheEnvelope()
        {
            Boot(ReadyOnDayTwo, 2);
            Assert.IsTrue(WalkToTheBed());

            home.Gift.BackButton.onClick.Invoke();

            Assert.IsFalse(home.Gift.IsOpen);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.IsTrue(home.View.GiftShown);
            Assert.AreEqual(40, controller.Save.Money);
            Rest(StepAway);
            Assert.IsFalse(home.Gift.IsOpen, "he has to step away first");
            StepAwayFromTheBed();
            Assert.IsTrue(WalkToTheBed(), "and then it opens again");
        }

        [Test]
        public void BehindTheGift_NothingMoves()
        {
            Boot(ReadyOnDayTwo, 2);
            Assert.IsTrue(WalkToTheBed());
            Assert.IsTrue(home.Blocked);
            Assert.IsFalse(home.CanLeave);
            Vec2 guard = home.Sim.Guard.Pose.Position;
            Vec2 player = home.Sim.PlayerPosition;
            int letters = home.Sim.Letters.Count;

            for (int frame = 0; frame < Frames; frame++) controller.Frame(Tick);
            home.Screen.EscapeButton.onClick.Invoke();

            Assert.AreEqual(guard.Y, home.Sim.Guard.Pose.Position.Y, 1e-3f, "the guard");
            Assert.AreEqual(player.X, home.Sim.PlayerPosition.X, 1e-3f, "the player");
            Assert.AreEqual(letters, home.Sim.Letters.Count, "the letters");
            Assert.IsNull(controller.Sim, "no level started from behind it");
        }

        [Test]
        public void ANewDayAtHome_BringsTheEnvelopeBack()
        {
            Boot(TakenOnDayTwo, 2);
            Rest(grace + 1f);
            Assert.IsFalse(home.View.GiftShown);

            days.Today = 3;
            controller.HomeAdvance(Vec2.Zero, HomeTick);

            Assert.IsTrue(home.View.GiftShown);
        }

        [Test]
        public void AKnownDayThatCameLate_IsNoticedAtHome()
        {
            Boot(Start, null);
            Rest(1f);
            Assert.IsFalse(home.View.GiftShown, "inside the grace");

            days.Today = 2;
            controller.HomeAdvance(Vec2.Zero, HomeTick);

            Assert.IsTrue(home.View.GiftShown, "a ready gift needs no grace");
        }

        [Test]
        public void AHomeFrameWithAGift_DoesNotAllocate()
        {
            Boot(ReadyOnDayTwo, 2);
            Rest(0.5f);
            for (int i = 0; i < 5; i++) controller.Frame(Tick);
            Assert.IsTrue(home.View.GiftShown);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(new Vec2(i % 20 < 10 ? 0.5f : -0.5f, 0f), Tick);
            });

            Assert.AreEqual(0L, bytes);
            Assert.IsFalse(home.Gift.IsOpen, "the walk stayed clear of the bed");
        }
    }
}
