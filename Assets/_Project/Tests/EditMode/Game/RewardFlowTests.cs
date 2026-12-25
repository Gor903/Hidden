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
    // Winning and stealing through the real scene and controller.
    public class RewardFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int MaxTicks = 4000;
        const int PanelTicks = 120;

        static readonly KitViewConfig Timings = new KitViewConfig();

        GameController controller;
        ActorLayer actors;
        MemoryWardrobeStore store;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
            Boot("1|money=cash:0");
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

        Cell Exit() => controller.Level.Map.Exits[0];

        void WinTheLevel()
        {
            Assert.IsTrue(ScriptedWalk.WalkTo(controller, Exit(), MaxTicks, Tick), "the walk to the exit should win");
            Assert.AreEqual(Outcome.Won, controller.Sim.Outcome);
        }

        [Test]
        public void Winning_PaysAtOnce_AndShowsThePanelAfterTheDelay()
        {
            store.Saves = 0;
            WinTheLevel();

            Assert.IsNotNull(controller.Run.Reward);
            Assert.AreEqual(controller.Run.Reward.Total, controller.Save.Money);
            Assert.AreEqual(1, store.Saves, "one write for the money and the marks");
            Assert.IsFalse(controller.Escaped.IsOpen, "the panel waits for its delay");

            for (int i = 0; i < PanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);

            Assert.IsTrue(controller.Escaped.IsOpen);
            Assert.AreEqual(controller.Run.Reward.Lines.Count, controller.Escaped.RowCount);
            Assert.AreEqual(controller.Save.Money.ToString(), controller.Escaped.BalanceText);
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf);
            Assert.AreEqual(1, store.Saves, "showing the panel writes nothing");
        }

        [Test]
        public void PlayAgain_HidesThePanel()
        {
            WinTheLevel();
            for (int i = 0; i < PanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Escaped.IsOpen);

            controller.Escaped.PlayAgainButton.onClick.Invoke();

            Assert.IsFalse(controller.Escaped.IsOpen);
            Assert.IsFalse(controller.Run.Over);
            Assert.AreEqual(Outcome.Playing, controller.Sim.Outcome);
        }

        [Test]
        public void TheShopOpensOverIt_AndComesBack()
        {
            WinTheLevel();
            for (int i = 0; i < PanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);

            controller.Escaped.ShopButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);
            Assert.IsTrue(controller.Escaped.IsOpen, "it stays underneath");

            controller.Shop.Close();
            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(controller.Escaped.IsOpen);

            controller.Escaped.KitButton.onClick.Invoke();
            Assert.IsTrue(controller.KitScreen.IsOpen);
            controller.KitScreen.Close();
            Assert.IsTrue(controller.Escaped.IsOpen);
        }

        void Advance(int ticks)
        {
            for (int i = 0; i < ticks; i++) controller.Advance(Vec2.Zero, Tick);
        }

        [Test]
        public void Stealing_ShowsTheAmount_TheBill_AndTheReach()
        {
            Assert.IsTrue(ScriptedWalk.Rob(controller, MaxTicks, Tick), "a guard should be robbed on the way");
            Advance(2);

            Loot loot = controller.Run.Loot;
            Assert.AreEqual(1, loot.Thefts);
            Assert.AreEqual(MoneyText.Gain(loot.LastAmount), controller.KitHud.GainText);
            Assert.IsTrue(actors.Looted.BillShown);
            Assert.AreEqual(ItemGesture.Reach, actors.PlayerGesture);
            Assert.AreEqual(OfficerState.Calm, controller.Sim.Officers[0].State, "he never feels it");

            Advance(Mathf.CeilToInt(Timings.gainSeconds / Tick) + 2);
            Assert.AreEqual("", controller.KitHud.GainText);
            Assert.IsFalse(actors.Looted.BillShown);
            Assert.AreEqual(0, store.Saves, "nothing is paid before the escape");
        }

        [Test]
        public void TheEnvelope_VanishesWhenTaken_AndStaysGoneInTheNextLife()
        {
            Cell spot = controller.Level.Envelope.Value;
            Assert.IsTrue(actors.Looted.EnvelopeShown);

            Assert.IsTrue(ScriptedWalk.WalkTo(controller, spot, MaxTicks, Tick), "the walk to the envelope should arrive");
            Advance(2);

            Assert.IsTrue(controller.Run.Loot.EnvelopeTaken);
            Assert.IsFalse(actors.Looted.EnvelopeShown);
            Assert.AreEqual(MoneyText.Gain(controller.Run.Loot.EnvelopeWorth), controller.KitHud.GainText);

            StealthSim lifeOne = controller.Sim;
            lifeOne.Officers[0].RaiseAlert(lifeOne.PlayerPosition);
            for (int i = 0; i < MaxTicks && controller.Sim == lifeOne; i++) controller.Advance(Vec2.Zero, Tick);

            Assert.AreNotSame(lifeOne, controller.Sim, "the shot should end the life");
            Assert.IsFalse(actors.Looted.EnvelopeShown);
            Assert.IsTrue(controller.Run.Loot.EnvelopeTaken);
        }

        [Test]
        public void AFirstVisit_TeachesStealing_AWonLevelDoesNot()
        {
            StealDef steal = controller.Save.Economy.steal;
            Assert.AreEqual(Strings.Get(Strings.Key.HintSteal, steal.min, steal.max), controller.KitHud.HintText);

            Advance(Mathf.CeilToInt(Timings.hintSeconds / Tick) + 2);
            Assert.AreEqual(Strings.Get(Strings.Key.HintStealTurns), controller.KitHud.HintText);

            Advance(Mathf.CeilToInt(Timings.hintSeconds / Tick) + 2);
            Assert.AreEqual("", controller.KitHud.HintText);

            Boot("1|money=cash:0|levels=level01");
            Assert.AreEqual("", controller.KitHud.HintText);
        }

        [Test]
        public void AnItemHint_ReplacesTheTeaching()
        {
            controller.KitHud.Say(Strings.Key.HintShock);
            Assert.AreEqual(Strings.Get(Strings.Key.HintShock), controller.KitHud.HintText);

            Advance(Mathf.CeilToInt(Timings.hintSeconds / Tick) + 2);

            Assert.AreEqual("", controller.KitHud.HintText, "the second teaching hint was cancelled with the first");
        }

        [Test]
        public void AFrameWithTheBillFlying_DoesNotAllocate()
        {
            Assert.IsTrue(ScriptedWalk.Rob(controller, MaxTicks, Tick));
            Advance(2);
            Assert.IsTrue(actors.Looted.BillShown);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 30; i++) controller.Advance(Vec2.Zero, Tick);
            });

            Assert.AreEqual(0L, bytes);
        }
    }
}
