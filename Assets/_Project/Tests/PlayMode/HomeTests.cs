using System.Collections;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hidden.Tests.PlayMode
{
    // The prison home in the real scene, with touches that go through the event system and the stick.
    public class HomeTests : InputTestFixture
    {
        const int CaptureFramerate = 60;
        const int Thumb = 1;
        const int Tapper = 2;
        const float ThumbRowFraction = 0.25f;
        const float WalkPush = 0.7f;
        const int WalkFrames = 40;
        const float MovedCells = 0.3f;

        Touchscreen screen;
        GameController game;

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            Time.captureFramerate = 0;
            base.TearDown();
        }

        IEnumerator Boot()
        {
            ShopServices.Override = () => new ShopServices(new MemoryWardrobeStore(), new NullPurchaseService());
            screen = InputSystem.AddDevice<Touchscreen>();
            Time.captureFramerate = CaptureFramerate;
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            game = Object.FindAnyObjectByType<GameController>();
            Assert.IsNotNull(game, "Game scene has no GameController.");
        }

        IEnumerator Tap(Component control)
        {
            Canvas.ForceUpdateCanvases();
            yield return null;
            var rect = (RectTransform)control.transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            BeginTouch(Tapper, at, screen: screen);
            yield return null;
            Assert.IsFalse(game.Stick.Stick.Active, "a tap on a button must not start the stick");
            EndTouch(Tapper, at, screen: screen);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheGameOpensAtHome_AndTheThumbWalksHim()
        {
            yield return Boot();
            Assert.IsTrue(game.Home.IsOpen);
            Assert.IsNull(game.Sim, "no level has started");
            Vec2 start = game.Home.Sim.PlayerPosition;
            Vector2 origin = new Vector2(Screen.width * 0.5f, Screen.height * ThumbRowFraction);
            float radius = Screen.width * new StealthConfig().stick.radiusScreenWidth;

            BeginTouch(Thumb, origin, screen: screen);
            yield return null;
            MoveTouch(Thumb, origin + Vector2.right * radius * WalkPush, screen: screen);
            for (int i = 0; i < WalkFrames; i++) yield return null;

            Assert.Greater(Vec2.Distance(start, game.Home.Sim.PlayerPosition), MovedCells, "pushing should walk him out of his cell");
            EndTouch(Thumb, origin, screen: screen);
        }

        // Once with a real finger, for the touches every job shares.
        [UnityTest]
        public IEnumerator APieceOfTheLaundry_FollowsAFingerIntoItsBasket()
        {
            yield return Boot();
            yield return Tap(game.Home.Screen.JobsButton);
            yield return Tap(game.Home.Jobs.WorkButton(JobCatalogue.Laundry));
            LaundryScreen laundry = game.Home.Laundry;
            Assert.IsTrue(laundry.IsOpen);
            LaundrySort sort = game.Home.Sort;
            Vector2 from = OnScreen(laundry, laundry.Layout.Piece(0));
            Vector2 to = OnScreen(laundry, laundry.Layout.Basket((int)sort.KindOf(sort.At(0))));

            BeginTouch(Tapper, from, screen: screen);
            yield return null;
            Assert.IsTrue(laundry.IsHolding);
            MoveTouch(Tapper, to, screen: screen);
            yield return null;
            EndTouch(Tapper, to, screen: screen);
            yield return null;

            Assert.AreEqual(1, sort.Sorted);
        }

        static Vector2 OnScreen(JobScreen job, Box box)
        {
            var area = (RectTransform)job.transform.Find("SafeArea");
            Vector3 at = area.TransformPoint(new Vector3(area.rect.xMin + box.X + box.W / 2f, area.rect.yMax - box.Y - box.H / 2f));
            return RectTransformUtility.WorldToScreenPoint(null, at);
        }

        [UnityTest]
        public IEnumerator JobsButton_OpensTheList_AndBack()
        {
            yield return Boot();

            yield return Tap(game.Home.Screen.JobsButton);
            Assert.IsTrue(game.Home.Jobs.IsOpen);

            yield return Tap(game.Home.Jobs.BackButton);
            Assert.IsFalse(game.Home.Jobs.IsOpen);
            Assert.IsTrue(game.Home.IsOpen);
            Assert.IsFalse(game.Stick.Stick.Active, "closing the list with a tap must not start the stick");
        }
    }
}
