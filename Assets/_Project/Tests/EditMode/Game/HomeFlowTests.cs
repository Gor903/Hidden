using System.Collections.Generic;
using System.Reflection;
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
    // The prison home through the real scene and controller; input is a test device and time is the test's own.
    public class HomeFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const float HomeTick = 0.05f;
        const int MaxTicks = 4000;
        const int PanelTicks = 120;
        const int Frames = 100;
        const int SeedsToTry = 200;
        const float Arrived = 0.08f;
        const float WalkPush = 0.5f;
        const float Eps = 1e-3f;
        const string Start = "1|money=cash:40";

        static IEnumerable<string> ReadyJobs => JobCatalogue.Ready;

        GameController controller;
        HomeController home;
        MemoryWardrobeStore store;
        Touchscreen screen;

        public override void Setup()
        {
            base.Setup();
            screen = InputSystem.AddDevice<Touchscreen>();
            Boot(Start);
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            base.TearDown();
        }

        void Boot(string saved, IDaySource days = null)
        {
            store = new MemoryWardrobeStore { Text = saved };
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

        // Every request comes within a blink, so the first of them can be waited for.
        void AskQuickly(int seed)
        {
            var serialized = new SerializedObject(home);
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath));
            config.prison.firstLetterSeconds = 0.05f;
            config.prison.letterMinSeconds = 0.05f;
            config.prison.letterMaxSeconds = 0.05f;
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            home.Bind(controller.Save, new UnknownDay(), (ulong)seed, controller.ListFor(controller.Save));
            home.Open();
        }

        void Rest(float seconds)
        {
            for (float t = 0f; t < seconds; t += HomeTick) controller.HomeAdvance(Vec2.Zero, HomeTick);
        }

        // Straight at the point, one stick push at a time, so the test needs no thumb.
        bool WalkTo(Vec2 to)
        {
            for (int i = 0; i < MaxTicks; i++)
            {
                PrisonSim sim = home.Sim;
                if (sim.State != PrisonState.Walking) return false;
                Vec2 way = to - sim.PlayerPosition;
                if (way.Length <= Arrived) return true;
                controller.HomeAdvance(way * (WalkPush / way.Length), HomeTick);
            }
            return false;
        }

        // Until the first request lies across the corridor from his own cell, then stands in front of it; false when nobody asks.
        bool GoToAPrisoner(out int room, string job = JobCatalogue.Laundry)
        {
            for (int seed = 1; seed < SeedsToTry; seed++)
            {
                AskQuickly(seed);
                Rest(0.2f);
                room = 1;
                if (!home.Sim.Letters.Open(room)) continue;
                home.Sim.Letters.Ask(room, LetterKind.Job, job: job);
                Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)), "the way to the corridor");
                WalkTo(home.Sim.Map.Spot(room));
                return home.Sim.State == PrisonState.AtPrisoner;
            }
            room = 0;
            return false;
        }

        // Stands in the corridor until the guard comes by.
        void BeSeen()
        {
            Assert.IsTrue(WalkTo(new Vec2(home.Sim.Map.CorridorX, home.Sim.Map.Door(0).Y)));
            for (int i = 0; i < MaxTicks && home.Sim.State == PrisonState.Walking; i++) controller.HomeAdvance(Vec2.Zero, HomeTick);
            Assert.AreEqual(PrisonState.Seen, home.Sim.State);
        }

        void SortEverything()
        {
            LaundryScreen laundry = home.Laundry;
            LaundrySort sort = home.Sort;
            LaundryLayout layout = laundry.Layout;
            while (!sort.Done)
            {
                Box piece = layout.Piece(0);
                Box basket = layout.Basket((int)sort.KindOf(sort.At(0)));
                Assert.IsTrue(laundry.Grab(new Vector2(piece.X + piece.W / 2f, piece.Y + piece.H / 2f)));
                laundry.Release(new Vector2(basket.X + basket.W / 2f, basket.Y + basket.H / 2f));
            }
        }

        static void Update(Component screenOrController)
        {
            MethodInfo update = screenOrController.GetType().GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
            update.Invoke(screenOrController, null);
        }

        [Test]
        public void Home_ShowsNoLevel_AndALevelShowsNoHome()
        {
            Assert.IsTrue(home.IsOpen);
            Assert.IsNull(controller.Sim, "no level has started");
            Assert.IsNull(controller.Level);
            Assert.IsFalse(Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<ActorLayer>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(controller.KitHud.gameObject.activeSelf);
            Assert.IsTrue(home.Screen.IsOpen);
            Assert.IsTrue(home.View.gameObject.activeSelf);

            controller.StartAttempt(Seed);

            Assert.IsFalse(home.IsOpen);
            Assert.IsFalse(home.Screen.IsOpen);
            Assert.IsFalse(home.View.gameObject.activeSelf);
            Assert.IsTrue(Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsTrue(Object.FindAnyObjectByType<ActorLayer>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsTrue(controller.KitHud.gameObject.activeSelf);
        }

        [Test]
        public void Escape_OpensTheList_AndPlayStartsLevelOne_WithTheSeedsLevel()
        {
            GameController.SeedOverride = Seed;

            home.Screen.EscapeButton.onClick.Invoke();
            Assert.IsTrue(home.Levels.IsOpen, "the level list opens first");
            Assert.IsNull(controller.Sim);
            home.Levels.PlayButton(0).onClick.Invoke();

            Assert.IsFalse(home.IsOpen);
            GeneratedLevel started = controller.Level;
            Vec2 guard = controller.Sim.Officers[0].Pose.Position;
            int guards = controller.Sim.Officers.Count;

            controller.StartAttempt(Seed);

            Assert.AreEqual(controller.Level.Seed, started.Seed);
            Assert.AreEqual(Seed, started.Seed);
            Assert.AreEqual(guards, controller.Sim.Officers.Count);
            Assert.AreEqual(guard.X, controller.Sim.Officers[0].Pose.Position.X, Eps);
            Assert.AreEqual(guard.Y, controller.Sim.Officers[0].Pose.Position.Y, Eps);
        }

        [Test]
        public void BackToThePrison_FromTheLostPanel_AndFromAWin()
        {
            controller.StartAttempt(Seed, 1);
            controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            StealthSim lost = controller.Sim;

            controller.Hud.CaughtBackButton.onClick.Invoke();

            Assert.IsTrue(home.IsOpen);
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf);
            Assert.IsNull(controller.Sim);

            controller.StartAttempt(Seed);
            Assert.IsTrue(ScriptedWalk.WalkTo(controller, controller.Level.Map.Exits[0], MaxTicks, Tick));
            for (int i = 0; i < PanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Escaped.IsOpen);

            controller.Escaped.BackButton.onClick.Invoke();

            Assert.IsTrue(home.IsOpen);
            Assert.IsFalse(controller.Escaped.IsOpen);
            Assert.AreNotSame(lost, controller.Sim);
        }

        [Test]
        public void TheShopAndKit_OpenFromHome_AndComeBack()
        {
            home.Screen.ShopButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);
            controller.Shop.Close();
            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(home.IsOpen);

            home.Screen.KitButton.onClick.Invoke();
            Assert.IsTrue(controller.KitScreen.IsOpen);
            controller.KitScreen.Close();
            Assert.IsTrue(home.IsOpen);
        }

        [Test]
        public void Seen_OpensThePopup_AndNothingMovesUntilOk()
        {
            AskQuickly(1);
            BeSeen();

            Assert.IsTrue(home.Screen.SeenOpen);
            Vec2 guard = home.Sim.Guard.Pose.Position;
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);
            Assert.AreEqual(guard.Y, home.Sim.Guard.Pose.Position.Y, Eps);
            Assert.AreEqual(home.Sim.Map.Home.X, home.Sim.PlayerPosition.X, Eps);

            home.Screen.OkButton.onClick.Invoke();

            Assert.IsFalse(home.Screen.SeenOpen);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [Test]
        public void Seen_ChangesNoMoneyItemOrLife()
        {
            AskQuickly(1);
            Rest(0.5f);
            string before = store.Text;
            int saves = store.Saves;

            BeSeen();
            home.Screen.OkButton.onClick.Invoke();

            Assert.AreEqual(before, store.Text);
            Assert.AreEqual(saves, store.Saves);
        }

        [Test]
        public void Buttons_DoNothingBehindThePopup()
        {
            AskQuickly(1);
            BeSeen();
            int asked = 0;
            home.LevelRequested += _ => asked++;
            home.ShopRequested += () => asked++;
            home.KitRequested += () => asked++;

            foreach (Button button in new[] { home.Screen.EscapeButton, home.Screen.JobsButton, home.Screen.KitButton, home.Screen.ShopButton })
                button.onClick.Invoke();

            Assert.AreEqual(0, asked);
            Assert.IsFalse(home.Levels.IsOpen);
            Assert.IsFalse(home.Jobs.IsOpen);
            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsFalse(controller.KitScreen.IsOpen);
            Assert.IsTrue(home.IsOpen);
        }

        [Test]
        public void ALetter_StartsTheLaundry_FinishingPaysOnce_AndUsesItUp()
        {
            Assert.IsTrue(GoToAPrisoner(out int room), "the walk across the corridor should reach him unseen");
            Assert.IsTrue(home.Laundry.IsOpen);
            int money = controller.Save.Money;
            int pay = controller.Save.JobPay(JobCatalogue.Laundry);
            store.Saves = 0;

            SortEverything();

            Assert.AreEqual(money + pay, controller.Save.Money);
            Assert.AreEqual(1, store.Saves, "one write for the money and the count");
            Assert.IsFalse(home.Sim.Letters.Open(room), "used up as soon as it is done");
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);

            home.Laundry.OkButton.onClick.Invoke();

            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.AreEqual(money + pay, controller.Save.Money, "leaving pays nothing more");
            Assert.AreEqual(1, store.Saves);
        }

        [TestCaseSource(nameof(ReadyJobs))]
        public void ALetter_OpensTheJobItNames_AndFinishingPaysThatJob_InOneWrite(string job)
        {
            Assert.IsTrue(GoToAPrisoner(out int room, job));
            Assert.AreEqual(job, home.Job.Job);
            int money = controller.Save.Money;
            int pay = controller.Save.JobPay(job);
            store.Saves = 0;

            JobHands.PlayAll(home.Job);

            Assert.AreEqual(money + pay, controller.Save.Money);
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains(job + ":1", store.Text);
            Assert.IsFalse(home.Sim.Letters.Open(room));
            home.Job.OkButton.onClick.Invoke();
            Assert.IsNull(home.Job);
            Assert.IsTrue(home.CanLeave);
        }

        [TestCaseSource(nameof(ReadyJobs))]
        public void FromTheList_EveryReadyJobOpens_AndGivingUpComesBackUnpaid(string job)
        {
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(job).onClick.Invoke();
            Assert.AreEqual(job, home.Job.Job);
            Assert.IsTrue(home.Blocked);
            store.Saves = 0;

            JobHands.Play(home.Job);
            home.Job.BackButton.onClick.Invoke();

            Assert.AreEqual(0, store.Saves);
            Assert.IsNull(home.Job);
            Assert.IsTrue(home.Jobs.IsOpen);
        }

        [TestCase(JobCatalogue.Dishes)]
        [TestCase(JobCatalogue.Garden)]
        public void WhenTimeRunsOut_HeTriesAgainAtOnce_AndLosesNothing(string job)
        {
            Assert.IsTrue(GoToAPrisoner(out int room, job));
            string saved = store.Text;
            JobTask first = home.Task;
            home.Job.Step(100f);
            Assert.IsTrue(first.TimeUp);

            home.Job.OkButton.onClick.Invoke();

            Assert.AreEqual(job, home.Job.Job);
            Assert.AreNotSame(first, home.Task);
            Assert.IsFalse(home.Task.Over);
            Assert.AreEqual(saved, store.Text, "no money, no life and no count changed");
            Assert.IsTrue(home.Sim.Letters.Open(room));
            JobHands.PlayAll(home.Job);
            Assert.IsFalse(home.Sim.Letters.Open(room), "the letter is still worth the job");
        }

        [Test]
        public void BackFromTheTimeUpPanel_IsTheBackArrow_NothingIsPaidAndTheLetterStays()
        {
            Assert.IsTrue(GoToAPrisoner(out int room, JobCatalogue.Dishes));
            home.Job.Step(100f);
            Assert.IsTrue(home.Task.TimeUp);
            store.Saves = 0;

            home.Job.BackButton.onClick.Invoke();

            Assert.IsNull(home.Job);
            Assert.AreEqual(0, store.Saves);
            Assert.IsTrue(home.Sim.Letters.Open(room));
        }

        [Test]
        public void TheHomeClosing_ClosesTheJob_AndKeepsTheLetter()
        {
            Assert.IsTrue(GoToAPrisoner(out int room));

            home.Close();

            Assert.IsNull(home.Job);
            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.IsTrue(home.Sim.Letters.Open(room));
        }

        // Every job in the catalogue is ready now, so the guard is tried with a name the catalogue does not have.
        const string NoSuchJob = "plumbing";

        [Test]
        public void ALetterForAJobWithNoGame_OpensTheLaundry()
        {
            Assert.IsTrue(GoToAPrisoner(out _, NoSuchJob));
            Assert.AreEqual(JobCatalogue.Laundry, home.Job.Job);
        }

        [Test]
        public void AskingTheListForAJobWithNoGame_OpensNothing()
        {
            home.Screen.JobsButton.onClick.Invoke();

            typeof(HomeController).GetMethod("Work", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(home, new object[] { NoSuchJob });

            Assert.IsNull(home.Job);
            Assert.IsTrue(home.Jobs.IsOpen);
        }

        [Test]
        public void GivingUp_PaysNothing_AndKeepsTheLetter()
        {
            Assert.IsTrue(GoToAPrisoner(out int room));
            int money = controller.Save.Money;
            store.Saves = 0;

            home.Laundry.BackButton.onClick.Invoke();

            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.AreEqual(money, controller.Save.Money);
            Assert.AreEqual(0, store.Saves);
            Assert.IsTrue(home.Sim.Letters.Open(room));
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [Test]
        public void FromTheList_LeavingComesBackToTheList()
        {
            home.Screen.JobsButton.onClick.Invoke();
            Assert.IsTrue(home.Jobs.IsOpen);

            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();
            Assert.IsTrue(home.Laundry.IsOpen);
            Assert.IsFalse(home.Jobs.IsOpen, "the list waits underneath, out of the way of the back key");
            Assert.IsTrue(home.Blocked);

            home.Laundry.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.IsTrue(home.Jobs.IsOpen, "back to the list");
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);

            home.Jobs.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Jobs.IsOpen);
            Assert.IsFalse(home.Blocked);
        }

        [Test]
        public void FromTheList_FinishingPaysOnce_AndLeavesTheLettersAlone()
        {
            AskQuickly(1);
            Rest(0.5f);
            int letters = home.Sim.Letters.Count;
            store.Saves = 0;
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();

            SortEverything();
            home.Laundry.OkButton.onClick.Invoke();

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(letters, home.Sim.Letters.Count);
            Assert.IsTrue(home.Jobs.IsOpen);
            Assert.AreEqual(MoneyText.Of(controller.Save.Money), home.Jobs.BalanceText);
        }

        [Test]
        public void TheBackKey_ClosesOnlyTheTopScreen_AndDoesNothingOnTheHomeScreen()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int asked = 0;
            home.LevelRequested += _ => asked++;
            home.ShopRequested += () => asked++;
            home.KitRequested += () => asked++;

            Press(keyboard.escapeKey);
            controller.Frame(Tick);
            Release(keyboard.escapeKey);
            Assert.IsTrue(home.IsOpen);
            Assert.AreEqual(0, asked);
            Assert.IsNull(controller.Sim);

            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();
            Press(keyboard.escapeKey);
            Update(home.Laundry);
            Update(home.Jobs);
            Release(keyboard.escapeKey);

            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.IsTrue(home.Jobs.IsOpen, "one press leaves one screen");
        }

        [Test]
        public void BehindTheShopOrTheKit_TheEscapeAndTheJobsButtons_DoNothing()
        {
            AskQuickly(1);
            Rest(0.5f);
            var covers = new[] { new System.Action(() => controller.OpenShop()), () => controller.OpenKit() };
            var uncovers = new[] { new System.Action(() => controller.Shop.Close()), () => controller.KitScreen.Close() };
            for (int i = 0; i < covers.Length; i++)
            {
                covers[i]();
                Assert.IsTrue(controller.Shop.IsOpen || controller.KitScreen.IsOpen, "cover " + i);

                home.Screen.EscapeButton.onClick.Invoke();
                home.Screen.JobsButton.onClick.Invoke();

                Assert.IsNull(controller.Sim, "no attempt starts behind cover " + i);
                Assert.IsTrue(home.IsOpen, "the prison stays open behind cover " + i);
                Assert.IsFalse(home.Jobs.IsOpen, "no job list opens behind cover " + i);
                Assert.IsFalse(home.Levels.IsOpen, "no level list opens behind cover " + i);
                uncovers[i]();
            }
            home.Screen.JobsButton.onClick.Invoke();
            Assert.IsTrue(home.Jobs.IsOpen, "uncovered again, the button works");
        }

        [Test]
        public void BehindAFullScreen_NothingMoves()
        {
            AskQuickly(1);
            Rest(0.5f);
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            var screens = new System.Action[]
            {
                () => home.Screen.JobsButton.onClick.Invoke(),
                () => { home.Screen.JobsButton.onClick.Invoke(); home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke(); },
                () => controller.OpenKit(),
                () => controller.OpenShop(),
            };
            var closers = new System.Action[]
            {
                () => home.Jobs.BackButton.onClick.Invoke(),
                () => { home.Laundry.BackButton.onClick.Invoke(); home.Jobs.BackButton.onClick.Invoke(); },
                () => controller.KitScreen.Close(),
                () => controller.Shop.Close(),
            };
            for (int i = 0; i < screens.Length; i++)
            {
                screens[i]();
                Assert.IsTrue(home.Blocked || controller.KitScreen.IsOpen || controller.Shop.IsOpen, "screen " + i + " should be open");
                Vec2 guard = home.Sim.Guard.Pose.Position;
                Vec2 player = home.Sim.PlayerPosition;
                int letters = home.Sim.Letters.Count;

                for (int frame = 0; frame < Frames; frame++) controller.Frame(Tick);

                Assert.AreEqual(guard.Y, home.Sim.Guard.Pose.Position.Y, Eps, "guard behind screen " + i);
                Assert.AreEqual(player.X, home.Sim.PlayerPosition.X, Eps, "player behind screen " + i);
                Assert.AreEqual(letters, home.Sim.Letters.Count, "letters behind screen " + i);
                closers[i]();
            }
        }

        [Test]
        public void ThePositionAndTheLetters_SurviveEveryVisit_AndALevelBringsHimHome()
        {
            AskQuickly(1);
            Rest(0.5f);
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            PrisonSim sim = home.Sim;
            Vec2 where = sim.PlayerPosition;
            int letters = sim.Letters.Count;
            Assert.Greater(letters, 0);

            controller.OpenShop();
            controller.Shop.Close();
            controller.OpenKit();
            controller.KitScreen.Close();
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();
            home.Laundry.BackButton.onClick.Invoke();
            home.Jobs.BackButton.onClick.Invoke();

            Assert.AreSame(sim, home.Sim);
            Assert.AreEqual(where.X, sim.PlayerPosition.X, Eps);
            Assert.AreEqual(where.Y, sim.PlayerPosition.Y, Eps);
            Assert.AreEqual(letters, sim.Letters.Count);

            controller.StartAttempt(Seed);
            controller.GoHome();

            Assert.AreSame(sim, home.Sim, "the same prison, not a new one");
            Assert.AreEqual(sim.Map.Home.X, sim.PlayerPosition.X, Eps);
            Assert.AreEqual(sim.Map.Home.Y, sim.PlayerPosition.Y, Eps);
            Assert.AreEqual(letters, sim.Letters.Count);
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [Test]
        public void GoingHomeFromALevel_StopsTheLevelCompletely()
        {
            controller.StartAttempt(Seed, 1);
            StealthSim level = controller.Sim;
            level.Officers[0].RaiseAlert(level.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            float elapsed = level.Elapsed;

            controller.Hud.CaughtBackButton.onClick.Invoke();
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);

            Assert.AreEqual(elapsed, level.Elapsed, 0f, "the old level does not run");
            Assert.IsFalse(Object.FindAnyObjectByType<ActorLayer>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(controller.KitHud.gameObject.activeSelf);
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<Canvas>().transform.Find("TopBar").gameObject.activeSelf, "the level's bar is not on the prison");
        }

        [Test]
        public void AHomeFrame_DoesNotAllocate()
        {
            AskQuickly(1);
            Rest(0.5f);
            for (int i = 0; i < 5; i++) controller.Frame(Tick);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(new Vec2(i % 20 < 10 ? 0.5f : -0.5f, 0f), Tick);
            });

            Assert.AreEqual(0L, bytes);
        }

        [Test]
        public void NewClothes_ShowInThePrison()
        {
            Boot("1|money=cash:5000");
            controller.ShopModel.Tap("outfit_ninja");
            controller.ShopModel.Press();
            controller.ShopModel.Restore();

            Assert.AreEqual(controller.ShopModel.Worn, home.Look);
            Transform worn = home.View.transform.Find("Player/Figure/Torso");
            StringAssert.StartsWith("outfit_ninja", worn.GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void WhatIsWorn_CanBeSetBeforeThePrisonIsDrawn()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            controller.UseFixedScreen(1080, 2400);
            ShopServices.Override = () => new ShopServices(new MemoryWardrobeStore { Text = "1|money=cash:5000" }, new EditorPurchaseService());
            home = controller.Home;

            Assert.DoesNotThrow(controller.Boot, "the clothes are put on while the view is still empty");
            Assert.AreEqual(0, home.View.transform.childCount);
            controller.ShopModel.Tap("outfit_ninja");
            controller.ShopModel.Press();
            controller.ShopModel.Restore();
            Assert.DoesNotThrow(() => home.Wear(controller.ShopModel.Worn));

            controller.GoHome();

            StringAssert.StartsWith("outfit_ninja", home.View.transform.Find("Player/Figure/Torso").GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void ClosingAScreenWithTheSameTouch_NeitherStartsTheStick_NorPressesWhatIsBeneath()
        {
            home.Screen.JobsButton.onClick.Invoke();
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(500f, 1200f), screen: screen);

            home.Jobs.BackButton.onClick.Invoke();
            controller.Frame(Tick);

            Assert.IsFalse(controller.Stick.Stick.Active, "the finger began on the list");
            Assert.IsTrue(home.IsOpen);
            Assert.IsNull(controller.Sim);
        }

        [Test]
        public void APause_LetsGoOfTheStick_AndLeavesThePopupWhereItWas()
        {
            AskQuickly(1);
            // The first free frame after arriving at the prison swallows a touch that was already down.
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(300f, 900f), screen: screen);
            controller.Frame(Tick);
            Assert.IsTrue(controller.Stick.Stick.Active);

            Pause(true);
            Assert.IsFalse(controller.Stick.Stick.Active);
            Pause(false);

            EndTouch(1, new Vector2(300f, 900f), screen: screen);
            BeSeen();
            Pause(true);
            Pause(false);
            Assert.IsTrue(home.Screen.SeenOpen, "the popup waits for its button, not for the clock");
            Assert.AreEqual(PrisonState.Seen, home.Sim.State);
        }

        void Pause(bool paused) =>
            typeof(GameController).GetMethod("OnApplicationPause", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller, new object[] { paused });

        [Test]
        public void ATouchOnTheBottomButtons_NeverStartsTheStick_WhileOneAboveThemDoes()
        {
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(300f, 100f), screen: screen);
            controller.Frame(Tick);
            Assert.IsFalse(controller.Stick.Stick.Active, "that is where the four buttons are");

            BeginTouch(2, new Vector2(300f, 900f), screen: screen);
            controller.Frame(Tick);
            Assert.IsTrue(controller.Stick.Stick.Active);
        }

        [Test]
        public void TheDay_ComesFromTheServices_AndAKnownOneShowsInTheList()
        {
            Boot(Start, new FixedDay { Today = 4 });

            home.Screen.JobsButton.onClick.Invoke();

            Assert.AreEqual(Strings.Get(Strings.Key.JobsSubDay, controller.Save.Economy.jobsAtFullPayPerDay), home.Jobs.SubText);
        }

        [Test]
        public void ADayThatChangesDuringTheLaundry_ShowsThePayThatArrives()
        {
            var days = new FixedDay { Today = 4 };
            Boot(Start, days);
            int full = controller.Save.JobPay(JobCatalogue.Laundry);
            for (int i = 0; i < controller.Save.Economy.jobsAtFullPayPerDay; i++) controller.Save.FinishJob(JobCatalogue.Laundry);
            int money = controller.Save.Money;
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();

            days.Today = 5;
            SortEverything();

            Assert.AreEqual(money + full, controller.Save.Money);
            Assert.AreEqual(Strings.Get(Strings.Key.LaundryDone, MoneyText.Of(full)), home.Laundry.SortedText);
        }

        sealed class FixedDay : IDaySource
        {
            public int? Today { get; set; }
        }
    }
}
