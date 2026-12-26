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
    // Requests and loans through the real scene and controller; nobody asks unless the test makes them.
    public class LendFlowTests : InputTestFixture
    {
        const float Tick = 1f / 60f;
        const float HomeTick = 0.05f;
        const float Never = 100000f;
        const float Arrived = 0.08f;
        const float WalkPush = 0.5f;
        const float Eps = 1e-3f;
        const int MaxTicks = 4000;
        const int Frames = 100;
        const int Nico = 1;
        const int Tom = 2;
        const int Slick = 3;
        const int Doc = 4;
        const string Rich = "1|money=cash:100";
        const string FoundRadio = Rich + "|help=who:nico,what:radio,where:level01,pay:40,found:1";
        const string LostRadio = Rich + "|help=who:nico,what:radio,where:level01,pay:40,found:0";
        const string DuePaid = Rich + "|loan=who:nico,lent:50,back:60,left:0,pays:1";
        const string DueLied = Rich + "|loan=who:nico,lent:50,back:60,left:0,pays:0";
        const string OneToGoPaid = Rich + "|loan=who:nico,lent:50,back:60,left:1,pays:1";
        const string TwoToGo = Rich + "|loan=who:nico,lent:50,back:60,left:2,pays:1";
        static readonly string[] Levels = { "level01", "level02" };

        GameController controller;
        HomeController home;
        MemoryWardrobeStore store;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            base.TearDown();
        }

        void Boot(string saved)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService(), null);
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
            Quiet();
        }

        // A prison where nobody asks by himself, with the levels a player could have.
        void Quiet()
        {
            var serialized = new SerializedObject(home);
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath));
            config.prison.firstLetterSeconds = Never;
            config.prison.letterMinSeconds = Never;
            config.prison.letterMaxSeconds = Never;
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            home.Bind(controller.Save, new UnknownDay(), 1, new LevelList(new[] { LevelOne.Def(), LaterLevels.Two() }, controller.Save, 3));
            home.Open();
        }

        bool Ask(int room, LetterKind kind, bool pays = true) => home.Sim.Letters.Ask(room, kind, pays);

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

        // Across the corridor and up to him; true once one of his screens has opened.
        bool GoTo(int room)
        {
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)), "the way to the corridor");
            WalkTo(home.Sim.Map.Spot(room));
            return home.Blocked;
        }

        void Rest(int ticks)
        {
            for (int i = 0; i < ticks; i++) controller.HomeAdvance(Vec2.Zero, HomeTick);
        }

        [Test]
        public void AHelpBubble_OpensHisScreen_AndTakingItShowsWhatToDo()
        {
            Boot(Rich);
            Assert.IsTrue(Ask(Nico, LetterKind.Help));
            Offer offer = home.Sim.Letters.Offer(Nico);
            string thing = ThingCatalogue.Name(offer.Thing);
            int level = HomeHint.LevelNumber(Levels, offer.Level);

            Assert.IsTrue(GoTo(Nico));

            Assert.AreEqual(PrisonState.AtPrisoner, home.Sim.State);
            Assert.IsTrue(home.Help.IsOpen);
            Assert.IsFalse(home.Loan.IsOpen);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpAsk, thing, level), home.Help.SpeechText);
            Assert.IsTrue(home.Blocked);
            store.Saves = 0;

            home.Help.TakeButton.onClick.Invoke();

            Assert.IsFalse(home.Help.IsOpen);
            Assert.AreEqual(1, store.Saves, "the request is one write");
            StringAssert.Contains("|help=who:nico,what:" + offer.Thing, store.Text);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.IsFalse(home.Sim.Letters.Open(Nico));
            Assert.AreEqual(HomeHint.Of(controller.Save, Levels), home.Screen.HintText);
            Assert.AreEqual(Strings.Get(Strings.Key.HintFind, Roster.Name(Nico), thing, level), home.Screen.HintText);
        }

        [Test]
        public void NotNow_KeepsTheLetter_UntilHeStepsAwayAndComesBack()
        {
            Boot(Rich);
            Assert.IsTrue(Ask(Nico, LetterKind.Help));
            Assert.IsTrue(GoTo(Nico));
            string words = home.Help.SpeechText;
            store.Saves = 0;

            home.Help.LaterButton.onClick.Invoke();

            Assert.IsFalse(home.Help.IsOpen);
            Assert.AreEqual(0, store.Saves);
            Assert.IsFalse(controller.Save.Help.Active);
            Assert.IsTrue(home.Sim.Letters.Open(Nico));
            Rest(20);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State, "he has to step away first");

            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            WalkTo(home.Sim.Map.Spot(Nico));

            Assert.IsTrue(home.Help.IsOpen);
            Assert.AreEqual(words, home.Help.SpeechText, "the same offer, word for word");
        }

        [Test]
        public void BringingTheThing_PaysOnce_AndThanks()
        {
            Boot(FoundRadio);
            Rest(2);
            Assert.AreEqual("thing_radio", home.View.BubbleIcon(Nico).name);
            Assert.AreEqual(Strings.Get(Strings.Key.HintBring, Roster.Name(Nico), ThingCatalogue.Name("radio")), home.Screen.HintText);
            int money = controller.Save.Money;
            store.Saves = 0;

            Assert.IsTrue(GoTo(Nico));

            Assert.AreEqual(PrisonState.Walking, home.Sim.State, "the thanks does not wait for anything");
            Assert.IsTrue(home.Outcome.IsOpen);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpThanks, ThingCatalogue.Name("radio"), MoneyText.Of(40)), home.Outcome.SpeechText);
            Assert.AreEqual(money + 40, controller.Save.Money);
            Assert.AreEqual(1, store.Saves, "the pay and the end of the request are one write");
            StringAssert.DoesNotContain("help=", store.Text);
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), home.Screen.HintText);

            home.Outcome.OkButton.onClick.Invoke();
            Rest(20);

            Assert.IsFalse(home.Outcome.IsOpen);
            Assert.AreEqual(money + 40, controller.Save.Money, "nothing is paid twice");
            Assert.IsNull(home.View.BubbleIcon(Nico));
        }

        [Test]
        public void Lending_TakesTheMoney_AndTheOtherLoanBubblesGo()
        {
            Boot(Rich);
            Assert.IsTrue(Ask(Nico, LetterKind.Loan));
            Assert.IsTrue(Ask(Tom, LetterKind.Loan));
            Assert.IsTrue(Ask(Slick, LetterKind.Loan));
            Assert.IsTrue(Ask(Doc, LetterKind.Job));
            Assert.IsTrue(GoTo(Nico));
            Assert.IsTrue(home.Loan.IsOpen);
            int amount = home.Loan.SelectedAmount;
            store.Saves = 0;

            home.Loan.LendButton.onClick.Invoke();

            Assert.IsFalse(home.Loan.IsOpen);
            Assert.AreEqual(100 - amount, controller.Save.Money);
            Assert.AreEqual(1, store.Saves, "the money and the loan are one write");
            Assert.IsTrue(controller.Save.Loan.Active);
            Assert.AreEqual((Nico, amount), (controller.Save.Loan.Room, controller.Save.Loan.Lent));
            Assert.IsFalse(home.Sim.Letters.Open(Nico) || home.Sim.Letters.Open(Tom) || home.Sim.Letters.Open(Slick));
            Assert.IsTrue(home.Sim.Letters.Open(Doc), "only loans are answered by a loan");
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.AreEqual(HomeHint.Of(controller.Save, Levels), home.Screen.HintText);

            home.Loan.LendButton.onClick.Invoke();
            Assert.AreEqual(1, store.Saves, "a second tap finds the screen closed");
        }

        [Test]
        public void NoThanks_RemovesTheLetter()
        {
            Boot(Rich);
            Assert.IsTrue(Ask(Nico, LetterKind.Loan));
            Assert.IsTrue(Ask(Tom, LetterKind.Loan));
            Assert.IsTrue(GoTo(Nico));
            store.Saves = 0;

            home.Loan.RefuseButton.onClick.Invoke();

            Assert.IsFalse(home.Loan.IsOpen);
            Assert.IsFalse(home.Sim.Letters.Open(Nico));
            Assert.IsTrue(home.Sim.Letters.Open(Tom));
            Assert.AreEqual(100, controller.Save.Money);
            Assert.AreEqual(0, store.Saves);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ADueLoan_ShowsOnTheNextHomeFrame_PaidAndLied(bool pays)
        {
            Boot(OneToGoPaid.Replace("pays:1", pays ? "pays:1" : "pays:0"));
            controller.Save.FinishJob(JobCatalogue.Laundry);
            int money = controller.Save.Money;
            Assert.IsFalse(home.Outcome.IsOpen, "nothing shows before the next frame");
            store.Saves = 0;

            controller.HomeAdvance(Vec2.Zero, HomeTick);

            Assert.IsTrue(home.Outcome.IsOpen);
            Assert.IsFalse(controller.Save.Loan.Active);
            Assert.AreEqual(1, store.Saves, "the money and the end of the loan are one write");
            if (pays)
            {
                Assert.AreEqual(money + 60, controller.Save.Money);
                Assert.AreEqual(Strings.Get(Strings.Key.LoanPaid, MoneyText.Of(60)), home.Outcome.SpeechText);
                Assert.IsFalse(home.Outcome.NoteShown);
            }
            else
            {
                Assert.AreEqual(money, controller.Save.Money, "what was lent is already gone");
                Assert.AreEqual(Strings.Get(Strings.Key.LoanLied), home.Outcome.SpeechText);
                Assert.AreEqual(MoneyText.Loss(50), home.Outcome.GainText);
                Assert.IsTrue(home.Outcome.NoteShown);
                StringAssert.Contains("liars=nico", store.Text);
            }
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), home.Screen.HintText);

            home.Outcome.OkButton.onClick.Invoke();
            Rest(20);
            Assert.IsFalse(home.Outcome.IsOpen);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ADueLoan_WaitsForTheJobsList_AndForTheShop(bool shop)
        {
            Boot(OneToGoPaid);
            if (shop) controller.OpenShop();
            else home.Screen.JobsButton.onClick.Invoke();
            Assert.IsTrue(shop ? controller.Shop.IsOpen : home.Jobs.IsOpen);
            controller.Save.FinishJob(JobCatalogue.Laundry);

            Rest(5);

            Assert.IsTrue(controller.Save.Loan.Due);
            Assert.IsFalse(home.Outcome.IsOpen, "the screen that is open is not interrupted");

            if (shop) controller.Shop.Close();
            else home.Jobs.BackButton.onClick.Invoke();
            Rest(1);

            Assert.IsTrue(home.Outcome.IsOpen);
            Assert.IsFalse(controller.Save.Loan.Active);
        }

        [TestCase(DuePaid)]
        [TestCase(DueLied)]
        public void ClosedBeforeReading_TheMoneyIsThere_AndNothingShowsTwice(string saved)
        {
            Boot(saved);
            Rest(1);
            Assert.IsTrue(home.Outcome.IsOpen);
            int money = controller.Save.Money;
            bool lied = controller.Save.Loan.LiedLast(Nico);
            string written = store.Text;

            Boot(written);
            Rest(5);

            Assert.IsFalse(home.Outcome.IsOpen, "it was settled once");
            Assert.AreEqual(money, controller.Save.Money);
            Assert.IsFalse(controller.Save.Loan.Active);
            Assert.AreEqual(lied, controller.Save.Loan.LiedLast(Nico), "a lie is remembered");
        }

        [Test]
        public void ALetterStaysWhenTheMoneyIsSpent_AndLendingIsOff()
        {
            Boot(Rich);
            Assert.IsTrue(Ask(Nico, LetterKind.Loan));
            Assert.IsTrue(Ask(Slick, LetterKind.Loan));
            int most = controller.Save.Economy.loan.Largest;
            Assert.IsTrue(controller.Save.Lend(Slick, most, home.Sim.Letters.Offer(Slick)), "the money goes elsewhere");
            Assert.AreEqual(100 - most, controller.Save.Money);
            Assert.IsTrue(GoTo(Nico));
            Assert.IsTrue(home.Loan.IsOpen);
            string written = store.Text;

            Assert.IsFalse(home.Loan.LendButton.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.LoanShort, MoneyText.Of(controller.Save.Economy.loan.Smallest)), home.Loan.LendText);
            home.Loan.LendButton.onClick.Invoke();
            Assert.AreEqual(written, store.Text);

            home.Loan.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Loan.IsOpen);
            Assert.IsTrue(home.Sim.Letters.Open(Nico), "the bubble stays");
        }

        [Test]
        public void GoingHomeWithTheThing_ShowsItInHisBubble()
        {
            Boot(FoundRadio);
            Rest(2);
            Assert.AreEqual("thing_radio", home.View.BubbleIcon(Nico).name);
            Assert.IsTrue(home.View.LetterShown(Nico));

            Boot(LostRadio);
            Rest(2);
            Assert.IsNull(home.View.BubbleIcon(Nico), "he has no thing yet");
            Assert.IsFalse(home.View.LetterShown(Nico));
            Assert.AreEqual(Strings.Get(Strings.Key.HintFind, Roster.Name(Nico), ThingCatalogue.Name("radio"), 1), home.Screen.HintText);
        }

        [Test]
        public void TheHomeClosing_HidesTheScreen_AndKeepsTheLetter()
        {
            Boot(Rich);
            Assert.IsTrue(Ask(Nico, LetterKind.Help));
            Assert.IsTrue(GoTo(Nico));
            Assert.IsTrue(home.Help.IsOpen);

            home.Close();

            Assert.IsFalse(home.Help.IsOpen);
            Assert.IsTrue(home.Sim.Letters.Open(Nico));
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void BehindEachScreen_NothingMoves(int which)
        {
            Boot(which == 2 ? FoundRadio : Rich);
            if (which < 2) Assert.IsTrue(Ask(Nico, which == 0 ? LetterKind.Help : LetterKind.Loan));
            Assert.IsTrue(Ask(Doc, LetterKind.Job));
            Assert.IsTrue(GoTo(Nico));
            Vec2 guard = home.Sim.Guard.Pose.Position;
            Vec2 player = home.Sim.PlayerPosition;
            int letters = home.Sim.Letters.Count;

            for (int frame = 0; frame < Frames; frame++) controller.Frame(Tick);

            Assert.AreEqual(guard.Y, home.Sim.Guard.Pose.Position.Y, Eps);
            Assert.AreEqual(player.X, home.Sim.PlayerPosition.X, Eps);
            Assert.AreEqual(letters, home.Sim.Letters.Count);
        }

        [Test]
        public void AHomeFrameWithBubblesAndALoan_DoesNotAllocate()
        {
            Boot(TwoToGo);
            Assert.IsTrue(Ask(Tom, LetterKind.Help));
            Assert.IsTrue(Ask(Slick, LetterKind.Job));
            Assert.IsTrue(Ask(Doc, LetterKind.Help));
            Rest(10);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(new Vec2(i % 20 < 10 ? 0.5f : -0.5f, 0f), Tick);
            });

            Assert.AreEqual(0L, bytes);
        }
    }
}
