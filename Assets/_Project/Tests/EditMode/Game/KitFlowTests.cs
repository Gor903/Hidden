using System.Reflection;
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

        void Boot(string saved, IPurchaseService purchases = null)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, purchases ?? new EditorPurchaseService());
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
            Assert.AreEqual(-1, controller.Run.Target(1), "the setup needs a distant guard");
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

        // Runs a screen's own frame, which the editor does not do.
        static void Frame(MonoBehaviour screen) =>
            screen.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(screen, null);

        [Test]
        public void ThePlus_LeadsToTheMoneyTab_AndBackToTheKit_WithTheSameItem_FromTheLostPanel()
        {
            EndTheRun();
            controller.Hud.CaughtKitButton.onClick.Invoke();
            KitScreen kit = controller.KitScreen;
            kit.CardButton(KitItem.Shock).onClick.Invoke();
            KitItemDef chosen = controller.KitModel.Selected;
            Assert.AreEqual(KitItem.Shock, chosen.Item);
            Assert.IsTrue(kit.PlusButton.gameObject.activeInHierarchy);

            kit.PlusButton.onClick.Invoke();

            Assert.IsFalse(kit.IsOpen);
            Assert.IsTrue(controller.Shop.IsOpen);
            Assert.AreSame(ShopTab.Money, controller.ShopModel.Tab);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf, "the panel stays where it was");

            controller.Shop.ActionButton.onClick.Invoke();
            controller.Shop.BackButton.onClick.Invoke();

            Assert.IsTrue(kit.IsOpen);
            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.AreSame(chosen, controller.KitModel.Selected);
            Assert.Greater(controller.Save.Money, 500);
            Assert.AreEqual(MoneyText.Of(controller.Save.Money), kit.BalanceText);
            kit.BackButton.onClick.Invoke();
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            Assert.IsFalse(kit.IsOpen);
        }

        [Test]
        public void ThePlus_AlsoWorksFromThePrisonHome()
        {
            controller.GoHome();
            controller.Home.Screen.KitButton.onClick.Invoke();
            Assert.IsTrue(controller.KitScreen.IsOpen);

            controller.KitScreen.PlusButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);
            Assert.AreSame(ShopTab.Money, controller.ShopModel.Tab);
            controller.Shop.BackButton.onClick.Invoke();

            Assert.IsTrue(controller.KitScreen.IsOpen);
            controller.KitScreen.BackButton.onClick.Invoke();
            Assert.IsFalse(controller.KitScreen.IsOpen || controller.Shop.IsOpen);
            Assert.IsTrue(controller.Home.CanLeave);
        }

        [Test]
        public void OneBackKeyPress_ClosesOnlyTheShop_NotTheKitUnderIt()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            controller.GoHome();
            controller.Home.Screen.KitButton.onClick.Invoke();
            controller.KitScreen.PlusButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);

            Press(keyboard.escapeKey);
            Frame(controller.Shop);
            Frame(controller.KitScreen);

            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(controller.KitScreen.IsOpen, "the same press");
        }

        [Test]
        public void WithoutAStore_TheKitHasNoPlus()
        {
            Boot("1|money=cash:500", new NullPurchaseService());
            controller.GoHome();
            controller.Home.Screen.KitButton.onClick.Invoke();

            Assert.IsTrue(controller.KitScreen.IsOpen);
            Assert.IsFalse(controller.KitScreen.PlusButton.gameObject.activeInHierarchy);
        }

        [Test]
        public void TheShopFromThePanel_ClosesBackToThePanel_AsBefore()
        {
            EndTheRun();
            controller.Hud.CaughtShopButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);

            controller.Shop.BackButton.onClick.Invoke();

            Assert.IsFalse(controller.Shop.IsOpen || controller.KitScreen.IsOpen);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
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
            controller.Tap(1);
            controller.Throw(0, new Vec2(0f, 0.5f));
            for (int i = 0; i < 10; i++) controller.Advance(Vec2.Zero, Tick);
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++) controller.Advance(Vec2.Zero, Tick);
            });
            Assert.AreEqual(0L, bytes);
        }

        SpriteRenderer Drawn(string path) => actors.transform.Find(path).GetComponent<SpriteRenderer>();

        MeshRenderer Mesh(string path) => actors.transform.Find(path).GetComponent<MeshRenderer>();

        // The hint to a tap that did nothing, with everything as it was before.
        void AssertRefused(int place, string hint)
        {
            int saves = store.Saves;
            controller.Tap(controller.Pad.SlotAt(place));
            StringAssert.Contains(hint, controller.KitHud.HintText);
            Assert.AreEqual(saves, store.Saves);
            Assert.AreEqual(ItemGesture.None, actors.PlayerGesture);
        }

        [Test]
        public void TheKnife_HoldsTheGuardFromBehind_AndTheHandShowsIt()
        {
            Boot("1|money=cash:0,knife:1,take:knife");
            AssertRefused(1, "reach his back");
            Assert.IsTrue(ScriptedWalk.CatchUp(controller, 0, MaxTicks, Tick), "the guard's back should be within reach");
            controller.Tap(0);
            controller.Advance(Vec2.Zero, Tick);

            Officer guard = controller.Sim.Officers[0];
            Assert.AreEqual(OfficerState.Held, guard.State);
            Assert.AreEqual(FigureClip.HandsUp, actors.OfficerClip(0));
            Assert.IsTrue(actors.PieShown(0));
            Assert.AreEqual(new KitViewConfig().held.b, Drawn("Officer0/Ring").color.b, 1e-3f);
            Assert.IsFalse(Mesh("OfficerCone0").enabled);
            Assert.AreEqual(ItemGesture.Point, actors.PlayerGesture);
            Assert.IsTrue(Drawn("Player/Figure/Held").enabled);
            Assert.AreEqual("kit_knife", Drawn("Player/Figure/Held").sprite.name);
            for (int i = 0; i < 60; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsFalse(Drawn("Player/Figure/Held").enabled, "and puts it away");
            Assert.AreEqual(OfficerState.Held, guard.State);
        }

        [Test]
        public void TheGun_PutsTheGuardDown_ForTheRestOfTheRun()
        {
            Boot("1|money=cash:0,gun:1,take:gun");
            Assert.IsTrue(ScriptedWalk.CatchUp(controller, 0, MaxTicks, Tick), "the guard should come in sight");
            controller.Tap(0);
            controller.Advance(Vec2.Zero, Tick);

            Assert.IsTrue(Drawn("PlayerTracer").enabled && Drawn("PlayerFlash").enabled);
            Assert.IsFalse(Drawn("Tracer").enabled, "the guards' own shot is another one");
            Assert.IsTrue(Drawn("ShotRing0").enabled);
            for (int i = 0; i < 120; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.AreEqual(FigureClip.Fallen, actors.OfficerClip(0));
            Assert.IsFalse(actors.PieShown(0));
            Assert.IsFalse(Mesh("OfficerCone0").enabled);
            Assert.AreEqual("guard_headOut", Drawn("Officer0/Figure/Head").sprite.name);
            Assert.IsNotNull(actors.transform.Find("Officer0/Cap"));
            Assert.IsNull(actors.transform.Find("Officer0/Pool"), "a guard never bleeds");
            Assert.IsFalse(Drawn("ShotRing0").enabled);
        }

        [Test]
        public void AGuardDownBeforeTheLevelIsDrawn_AlreadyLies()
        {
            controller.Sim.Officers[0].PutDown(controller.Sim.Officers[0].Pose);
            actors.Bind(controller.Sim, controller.Level, controller.Run.Weapon);
            Assert.AreEqual(FigureClip.Fallen, actors.OfficerClip(0));
            Assert.AreEqual("guard_headOut", Drawn("Officer0/Figure/Head").sprite.name);
            Assert.Less(Drawn("Officer0/Figure/Head").transform.localPosition.y, 20f, "his head is on the floor");
        }

        [Test]
        public void TheJammer_ShowsEveryCameraOff_UntilItEnds()
        {
            Boot("1|money=cash:0,jammer:2,take:jammer");
            controller.Tap(0);
            controller.Advance(Vec2.Zero, Tick);
            Assert.IsFalse(Mesh("CameraCone0").enabled);
            Assert.IsTrue(actors.CameraPieShown(0));
            Assert.AreEqual(new KitViewConfig().cameraOff.r, Drawn("Camera0/Body").color.r, 1e-3f);
            AssertHint("already off");
            for (int i = 0; i < MaxTicks && controller.Sim.Jammed; i++) controller.Advance(Vec2.Zero, Tick);
            controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(Mesh("CameraCone0").enabled);
            Assert.IsFalse(actors.CameraPieShown(0));
            Assert.AreEqual(1f, Drawn("Camera0/Body").color.r, 1e-3f);
        }

        void AssertHint(string words)
        {
            int saves = store.Saves;
            controller.Tap(0);
            StringAssert.Contains(words, controller.KitHud.HintText);
            Assert.AreEqual(saves, store.Saves);
        }

        [Test]
        public void TheSmokeCan_LeavesACloudOfTheRulesSize_AndNoCrash()
        {
            Boot("1|money=cash:0,smoke:1,take:smoke");
            controller.Throw(0, new Vec2(0f, 1f));
            controller.Advance(Vec2.Zero, Tick);
            Assert.AreEqual("kit_smoke", Drawn("Thrown0").sprite.name);
            Assert.AreEqual(ItemGesture.Throw, actors.PlayerGesture);
            for (int i = 0; i < 120 && controller.Sim.Smoke.Clouds.Count == 0; i++) controller.Advance(Vec2.Zero, Tick);
            controller.Advance(Vec2.Zero, Tick);

            SmokeCloud cloud = controller.Sim.Smoke.Clouds[0];
            Assert.IsTrue(Drawn("Smoke0").enabled);
            Assert.AreEqual(2f * cloud.Radius, Drawn("Smoke0").bounds.size.x, 0.02f);
            Assert.AreEqual(cloud.At.X, Drawn("Smoke0").transform.position.x, 1e-3f);
            Assert.IsFalse(controller.KitHud.CrashShown);
            for (int i = 0; i < MaxTicks && cloud.Thick; i++) controller.Advance(Vec2.Zero, Tick);
            controller.Advance(Vec2.Zero, Tick);
            Assert.IsFalse(Drawn("Smoke0").enabled);
        }

        [Test]
        public void AFrameWithSmokeAndAJam_DoesNotAllocate()
        {
            Boot("1|money=cash:0,smoke:1,jammer:1,take:smoke.jammer");
            controller.Tap(1);
            controller.Throw(0, new Vec2(0f, 0.5f));
            for (int i = 0; i < 60; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Sim.Jammed && controller.Sim.Smoke.Clouds.Count == 1);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++) controller.Advance(Vec2.Zero, Tick);
            }));
        }
    }
}
