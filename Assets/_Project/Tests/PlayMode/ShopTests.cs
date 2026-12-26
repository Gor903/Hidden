using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hidden.Tests.PlayMode
{
    // The way from the end-of-run panel through the shop and back, driven only by injected touches and keys; the store and the save are the test's own.
    public class ShopTests : InputTestFixture
    {
        const string GameScene = "Game";
        const string ChainId = "extra_gold_chain";
        // A fixed frame time makes a run reproducible whatever the CI machine's speed.
        const int CaptureFramerate = 60;
        const int MaxSeconds = 90;
        const ulong KnownSeed = 7;

        Touchscreen screen;
        GameController game;
        ActorLayer actors;
        MemoryWardrobeStore store;
        int nextTouchId = 1;

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            Time.captureFramerate = 0;
            base.TearDown();
        }

        // The override is set before the scene loads, so the game never reads or writes the PlayerPrefs.
        IEnumerator Boot(IPurchaseService purchases)
        {
            store = new MemoryWardrobeStore();
            ShopServices.Override = () => new ShopServices(store, purchases);
            GameController.SeedOverride = KnownSeed;
            screen = InputSystem.AddDevice<Touchscreen>();
            Time.captureFramerate = CaptureFramerate;
            SceneManager.LoadScene(GameScene);
            yield return null;
            yield return null;
            game = Object.FindAnyObjectByType<GameController>();
            Assert.IsNotNull(game, "Game scene has no GameController.");
            Assert.IsTrue(game.Home.IsOpen, "the game opens at the prison");
            Assert.IsNull(game.Sim, "no level has started yet");
            yield return Tap(game.Home.Screen.EscapeButton);
            Assert.IsTrue(game.Home.Levels.IsOpen, "the level list opens first");
            yield return Tap(game.Home.Levels.PlayButton(0));
            // The level's actors sleep until the level starts, and a search skips what sleeps.
            actors = Object.FindAnyObjectByType<ActorLayer>();
            Assert.IsNotNull(actors, "The level's actors are not awake.");
            Assert.IsNotNull(game.Sim, "The attempt did not start.");
            Assert.IsNotNull(game.ShopModel, "The game booted without a shop.");
            Assert.IsFalse(game.Shop.IsOpen);
        }

        // One life, an officer sent straight to the player, and then the wait for the panel the way a player would.
        IEnumerator EndTheRun()
        {
            game.StartAttempt(KnownSeed, 1);
            game.Sim.Officers[0].RaiseAlert(game.Sim.PlayerPosition);
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && !game.Hud.CaughtPanel.activeSelf; frame++) yield return null;
            Assert.IsTrue(game.Hud.CaughtPanel.activeSelf, "the caught panel should be showing");
            Assert.IsTrue(game.Run.Over);
        }

        // The shop's controls pivot at their top left corner, so the middle comes from the rect and not from the position.
        static Vector2 CentreOf(Component control)
        {
            var rect = (RectTransform)control.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        IEnumerator TouchAt(Vector2 point)
        {
            Assert.IsTrue(new Rect(0f, 0f, Screen.width, Screen.height).Contains(point), "the touch point " + point + " is off the screen");
            int id = nextTouchId++;
            BeginTouch(id, point);
            yield return null;
            Assert.IsFalse(game.Stick.Stick.Active, "a tap on a panel or the shop must not start the stick");
            EndTouch(id, point);
            yield return null;
            yield return null;
        }

        // A real touch on the control's centre, so the event system and the raycaster are in the path.
        IEnumerator Tap(Component control)
        {
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return TouchAt(CentreOf(control));
        }

        IEnumerator OpenTheShop()
        {
            yield return Tap(game.Hud.CaughtShopButton);
            Assert.IsTrue(game.Shop.IsOpen, "a tap on the panel's Shop button should open the shop");
        }

        SpriteRenderer Worn(string layer) => actors.transform.Find("Player/Figure/" + layer).GetComponent<SpriteRenderer>();

        static int TabOf(ItemSlot slot) => ShopTab.All.ToList().FindIndex(t => t.Slot == slot);

        [UnityTest]
        public IEnumerator BuyingTheChain_ThenBack_ThenTryAgain_ShowsItInTheNewLevel()
        {
            yield return Boot(new EditorPurchaseService());
            yield return EndTheRun();
            StealthSim ended = game.Sim;
            Assert.IsFalse(Worn("Chest").enabled, "he starts without it");

            yield return OpenTheShop();
            yield return Tap(game.Shop.TabButton(TabOf(ItemSlot.Extra)));
            Assert.AreEqual(ItemSlot.Extra, game.ShopModel.Tab.Slot);
            yield return Tap(game.Shop.CardButton(ChainId));
            Assert.AreEqual(ShopButton.Buy, game.ShopModel.Button);
            Assert.AreEqual(0, store.Saves, "trying on saves nothing");

            yield return Tap(game.Shop.ActionButton);
            Assert.AreEqual("Gold chain is yours!", game.Shop.Message);
            Assert.IsTrue(game.ShopModel.Worn.Wears(ChainId));
            Assert.AreEqual(1, store.Saves);

            yield return Tap(game.Shop.BackButton);
            Assert.IsFalse(game.Shop.IsOpen);
            Assert.IsTrue(game.Hud.CaughtPanel.activeSelf, "back leads to the same panel");
            Assert.AreSame(ended, game.Sim, "leaving the shop starts nothing");
            Assert.IsTrue(Worn("Chest").enabled, "he wears it behind the panel");

            yield return Tap(game.Hud.CaughtButton);
            Assert.AreNotSame(ended, game.Sim, "Try again should start a new level");
            Assert.IsFalse(game.Hud.CaughtPanel.activeSelf);
            Assert.IsTrue(Worn("Chest").enabled, "and in the new level");
        }

        [UnityTest]
        public IEnumerator WithoutAStore_NoPaidItemCanBeBought_AndNothingIsGranted()
        {
            yield return Boot(new NullPurchaseService());
            yield return EndTheRun();
            yield return OpenTheShop();

            var visited = new List<string>();
            for (int i = 0; i < game.ShopModel.Tabs.Count; i++)
            {
                yield return Tap(game.Shop.TabButton(i));
                foreach (ItemDef item in Catalogue.InSlot(game.ShopModel.Tabs[i].Slot).Where(item => !item.Free))
                {
                    yield return Tap(game.Shop.CardButton(item.Id));
                    Assert.AreSame(item, game.ShopModel.Selected, item.Id + " should be tried on");
                    Assert.IsFalse(game.Shop.ActionButton.gameObject.activeSelf, "a buy button for " + item.Id);
                    Assert.AreEqual("", game.Shop.PriceText(item.Id), "a price for " + item.Id);
                    visited.Add(item.Id);
                }
            }
            yield return Tap(game.Shop.RestoreButton);

            CollectionAssert.AreEquivalent(Catalogue.Items.Where(item => !item.Free).Select(item => item.Id), visited, "every paid item has to be looked at");
            foreach (string id in visited) Assert.IsFalse(game.ShopModel.Owns(id), id + " was granted");
            Assert.AreEqual(Look.Default, game.ShopModel.Worn);
            Assert.AreEqual(0, store.Saves);

            yield return Tap(game.Shop.BackButton);
            Assert.IsTrue(game.Hud.CaughtPanel.activeSelf);
            Assert.IsFalse(Worn("Chest").enabled, "no chain");
            Assert.IsFalse(Worn("Crown").enabled, "no cap");
        }

        [UnityTest]
        public IEnumerator Escape_ClosesTheShop_AndLeavesThePanel()
        {
            yield return Boot(new EditorPurchaseService());
            yield return EndTheRun();
            StealthSim ended = game.Sim;
            yield return OpenTheShop();
            yield return Tap(game.Shop.TabButton(TabOf(ItemSlot.Extra)));
            yield return Tap(game.Shop.CardButton(ChainId));
            Assert.IsTrue(game.ShopModel.Shown.Wears(ChainId), "something is tried on");

            // Queued only, so the key lands in the next frame's input update, where the shop's Update reads it.
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
            Release(keyboard.escapeKey, queueEventOnly: true);
            yield return null;

            Assert.IsFalse(game.Shop.IsOpen, "Escape should close the shop");
            Assert.IsTrue(game.Hud.CaughtPanel.activeSelf, "and leave the panel");
            Assert.AreSame(ended, game.Sim);
            Assert.AreEqual(Look.Default, game.ShopModel.Shown, "the try-on is dropped");
            Assert.AreEqual(0, store.Saves);
        }

        [UnityTest]
        public IEnumerator ATouchOverTheTryAgainButton_InsideTheShop_DoesNotRestart()
        {
            yield return Boot(new EditorPurchaseService());
            yield return EndTheRun();
            StealthSim ended = game.Sim;
            ulong seed = game.Level.Seed;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Vector2 tryAgain = CentreOf(game.Hud.CaughtButton);

            yield return OpenTheShop();
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = tryAgain }, hits);
            Assert.IsNotEmpty(hits, "nothing at all is under the point");
            Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(game.Shop.transform), "the first thing under the point is " + hits[0].gameObject.name);

            yield return TouchAt(tryAgain);

            Assert.AreSame(ended, game.Sim, "the panel behind must not restart");
            Assert.AreEqual(seed, game.Level.Seed);
            Assert.IsTrue(game.Run.Over);
            Assert.IsTrue(game.Hud.CaughtPanel.activeSelf);
        }
    }
}
