using System.Collections;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hidden.Tests.PlayMode
{
    // A bottle thrown and a kit changed with injected touches on the real screen; the save is the test's own.
    public class KitTests : InputTestFixture
    {
        const ulong KnownSeed = 7;
        const int CaptureFramerate = 60;
        const int MaxSeconds = 90;
        const int Thumb = 1;
        const int Tapper = 2;

        Touchscreen screen;
        GameController game;
        MemoryWardrobeStore store;

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            Time.captureFramerate = 0;
            base.TearDown();
        }

        IEnumerator Boot(string saved)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new NullPurchaseService());
            GameController.SeedOverride = KnownSeed;
            screen = InputSystem.AddDevice<Touchscreen>();
            Time.captureFramerate = CaptureFramerate;
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            game = Object.FindAnyObjectByType<GameController>();
            Assert.IsTrue(game.Home.IsOpen, "the game opens at the prison");
            Assert.IsNull(game.Sim, "no level has started yet");
            yield return Tap(game.Home.Screen.EscapeButton);
            Assert.IsTrue(game.Home.Levels.IsOpen, "the level list opens first");
            yield return Tap(game.Home.Levels.PlayButton(0));
            Assert.IsNotNull(game.Sim, "The attempt did not start.");
        }

        IEnumerator Tap(Component control)
        {
            Canvas.ForceUpdateCanvases();
            yield return null;
            var rect = (RectTransform)control.transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            BeginTouch(Tapper, at, screen: screen);
            yield return null;
            EndTouch(Tapper, at, screen: screen);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANewPlayer_ThrowsTheFreeBottle_AndItIsGone()
        {
            yield return Boot(null);
            Vector2 button = game.KitHud.ButtonCentre(0);
            Vector2 far = button + new Vector2(0f, Screen.width * 0.3f);

            BeginTouch(Thumb, button, screen: screen);
            yield return null;
            MoveTouch(Thumb, far, screen: screen);
            yield return null;
            Assert.IsFalse(game.Stick.Stick.Active, "an item button never starts the stick");
            Assert.IsTrue(game.Pad.Aiming);
            EndTouch(Thumb, far, screen: screen);
            yield return null;
            yield return null;

            Assert.AreEqual(1, game.Sim.Flights.Count);
            Assert.AreEqual(0, game.Save.Owned(KitItem.Bottle));
            Assert.AreEqual(1, store.Saves);
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && !game.KitHud.CrashShown; frame++) yield return null;
            Assert.IsTrue(game.KitHud.CrashShown);
        }

        [UnityTest]
        public IEnumerator BuyingInTheKitScreen_ReachesTheNextLevel()
        {
            yield return Boot("1|money=cash:1000");
            game.StartAttempt(KnownSeed, 1);
            game.Sim.Officers[0].RaiseAlert(game.Sim.PlayerPosition);
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && !game.Hud.CaughtPanel.activeSelf; frame++) yield return null;

            yield return Tap(game.Hud.CaughtKitButton);
            Assert.IsTrue(game.KitScreen.IsOpen);
            yield return Tap(game.KitScreen.CardButton(KitItem.Shock));
            yield return Tap(game.KitScreen.BuyButton);
            Assert.AreEqual(1, game.Save.Owned(KitItem.Shock));
            yield return Tap(game.KitScreen.BackButton);
            yield return Tap(game.Hud.CaughtButton);

            Assert.IsTrue(game.KitHud.ButtonShown(1));
        }

        [UnityTest]
        public IEnumerator TappingTheJammer_SwitchesTheCamerasOff_AndBackOn()
        {
            yield return Boot("1|money=cash:0,jammer:1,take:jammer");
            Vector2 button = game.KitHud.ButtonCentre(1);
            BeginTouch(Thumb, button, screen: screen);
            yield return null;
            EndTouch(Thumb, button, screen: screen);
            yield return null;

            Assert.IsTrue(game.Sim.Jammed);
            Assert.AreEqual(0, game.Save.Owned(KitItem.Jammer));
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && game.Sim.Jammed; frame++) yield return null;
            Assert.IsFalse(game.Sim.Jammed);
        }
    }
}
