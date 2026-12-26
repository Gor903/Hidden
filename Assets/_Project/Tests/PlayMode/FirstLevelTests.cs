using System.Collections;
using System.Collections.Generic;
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
    // Boots the real Game scene and drives it through injected touches, never through the controller's own methods.
    public class FirstLevelTests : InputTestFixture
    {
        const string GameScene = "Game";
        const int TouchId = 1;
        const int ButtonTouchId = 2;
        // A fixed frame time makes a run reproducible whatever the CI machine's speed.
        const int CaptureFramerate = 60;
        const float FrameSeconds = 1f / CaptureFramerate;
        const float ThumbRowFraction = 0.25f;
        const float UpperRowFraction = 0.75f;
        const float RunPush = 0.9f;
        const float ArrivedDistance = 0.02f;
        const int SettleFrames = 40;
        const int MaxSeconds = 90;
        const ulong KnownSeed = 7;

        Touchscreen screen;
        GameController game;
        readonly StealthConfig stealth = new StealthConfig();

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            Time.captureFramerate = 0;
            base.TearDown();
        }

        IEnumerator Boot(ulong? seed)
        {
            // Winning writes the save, and that must not be the one a person plays with in this editor.
            var store = new MemoryWardrobeStore();
            ShopServices.Override = () => new ShopServices(store, new NullPurchaseService());
            GameController.SeedOverride = seed;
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
            Assert.IsNotNull(game.Sim, "The attempt did not start.");
        }

        Vector2 ScreenPoint(float fractionY) => new Vector2(Screen.width * 0.5f, Screen.height * fractionY);

        float RadiusPixels => Screen.width * stealth.stick.radiusScreenWidth;

        float WalkPush => (stealth.move.walkFrom + stealth.move.runFrom) / 2f;

        // A real touch on the button's centre, so the event system and the raycaster are in the path.
        IEnumerator Tap(Button button)
        {
            Canvas.ForceUpdateCanvases();
            yield return null;
            var rect = (RectTransform)button.transform;
            Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            BeginTouch(ButtonTouchId, centre);
            yield return null;
            Assert.IsFalse(game.Stick.Stick.Active, "a tap on the panel must not start the stick");
            EndTouch(ButtonTouchId, centre);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TouchInThumbZone_MovesPlayer()
        {
            yield return Boot(KnownSeed);
            Vec2 start = game.Sim.PlayerPosition;
            Vector2 origin = ScreenPoint(ThumbRowFraction);

            BeginTouch(TouchId, origin);
            yield return null;
            MoveTouch(TouchId, origin + Vector2.up * RadiusPixels * WalkPush);
            for (int i = 0; i < 30; i++) yield return null;

            Assert.AreEqual(Stance.Walk, game.Sim.Stance);
            Assert.Greater(game.Sim.PlayerPosition.Y, start.Y + 0.5f, "pushing up should walk the player up");
            EndTouch(TouchId, origin);
        }

        [UnityTest]
        public IEnumerator TouchInUpperHalf_DoesNothing()
        {
            yield return Boot(KnownSeed);
            Vec2 start = game.Sim.PlayerPosition;
            Vector2 origin = ScreenPoint(UpperRowFraction);

            BeginTouch(TouchId, origin);
            yield return null;
            MoveTouch(TouchId, origin + Vector2.up * RadiusPixels);
            for (int i = 0; i < 20; i++) yield return null;

            Assert.IsFalse(game.Stick.Stick.Active, "a touch above the thumb zone must not start the stick");
            Assert.AreEqual(start.X, game.Sim.PlayerPosition.X, 1e-4f);
            Assert.AreEqual(start.Y, game.Sim.PlayerPosition.Y, 1e-4f);
            EndTouch(TouchId, origin);
        }

        // Aims at the point the solver expects the player to be at the current time, so the walk keeps the solver's timing.
        [UnityTest]
        public IEnumerator FollowingSolvedRoute_ShowsEscaped()
        {
            yield return Boot(KnownSeed);
            IReadOnlyList<Cell> route = game.Level.Solution.Route;
            float step = 1f / stealth.move.walkSpeed;
            Vector2 origin = ScreenPoint(ThumbRowFraction);
            BeginTouch(TouchId, origin);
            yield return null;

            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && game.Sim.Outcome == Outcome.Playing; frame++)
            {
                float index = (game.Sim.Elapsed + FrameSeconds) / step;
                int i0 = Mathf.Min((int)index, route.Count - 1);
                int i1 = Mathf.Min(i0 + 1, route.Count - 1);
                Vec2 target = Vec2.Lerp(route[i0].Center, route[i1].Center, index - (int)index);
                Vec2 toward = target - game.Sim.PlayerPosition;
                float distance = toward.Length;
                Vector2 finger = distance < ArrivedDistance
                    ? origin
                    : origin + new Vector2(toward.X, toward.Y) / distance * RadiusPixels * WalkPush;
                MoveTouch(TouchId, finger);
                yield return null;
            }
            for (int i = 0; i < SettleFrames; i++) yield return null;

            Assert.AreEqual(Outcome.Won, game.Sim.Outcome);
            Assert.IsTrue(game.Escaped.IsOpen, "the end screen should be showing");
            Assert.IsFalse(game.Hud.CaughtPanel.activeSelf);
            EndTouch(TouchId, origin);
        }

        // Steers at the officer until the life ends; a hand on the stick only works while the sim is playing.
        IEnumerator RunAtTheOfficer(Vector2 origin)
        {
            var path = new List<Cell>();
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && game.Sim.Outcome == Outcome.Playing; frame++)
            {
                Vec2 officer = game.Sim.Officers[0].Pose.Position;
                GridPath.Find(game.Level.Map, Cell.Of(game.Sim.PlayerPosition), Cell.Of(officer), path);
                Vec2 target = path.Count >= 2 ? path[1].Center : officer;
                Vec2 toward = target - game.Sim.PlayerPosition;
                float distance = Mathf.Max(toward.Length, ArrivedDistance);
                MoveTouch(TouchId, origin + new Vector2(toward.X, toward.Y) / distance * RadiusPixels * RunPush);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RunningIntoTheOfficer_CostsLives_ThenEndsCaught_AndRestartGivesNewSeedAndFullLives()
        {
            yield return Boot(KnownSeed);
            Vector2 origin = ScreenPoint(ThumbRowFraction);
            int lives = stealth.lives.count;
            ulong seed = game.Level.Seed;
            Vec2 start = game.Sim.PlayerPosition;
            Assert.AreEqual(lives, game.Run.Lives);

            for (int life = 1; life <= lives; life++)
            {
                BeginTouch(TouchId, origin);
                yield return null;
                yield return RunAtTheOfficer(origin);
                EndTouch(TouchId, origin);
                StealthSim ended = game.Sim;
                Assert.AreNotEqual(Outcome.Playing, ended.Outcome, "life " + life + " never ended");
                Assert.AreEqual(lives - life, game.Run.Lives);
                // On this seed the shortest path meets the officer from behind, so the first life ends in a touch and not a shot.
                if (life == 1) Assert.AreEqual(Outcome.Caught, ended.Outcome);
                if (life == lives) break;

                Assert.IsFalse(game.Hud.CaughtPanel.activeSelf, "a lost life shows no panel");
                for (int frame = 0; frame < MaxSeconds * CaptureFramerate && game.Sim == ended; frame++) yield return null;
                Assert.AreNotSame(ended, game.Sim, "the stun never ended");
                Assert.AreEqual(seed, game.Level.Seed, "the same layout comes back");
                Assert.AreEqual(start.X, game.Sim.PlayerPosition.X, 1e-4f);
                Assert.AreEqual(start.Y, game.Sim.PlayerPosition.Y, 1e-4f);
                Assert.AreEqual(Outcome.Playing, game.Sim.Outcome);
            }
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && !game.Hud.CaughtPanel.activeSelf; frame++) yield return null;

            Assert.IsTrue(game.Run.Over);
            Assert.AreEqual(0, game.Run.Lives);
            Assert.IsTrue(game.Sim.Outcome == Outcome.Caught || game.Sim.Outcome == Outcome.Shot, "the last life ends in a touch or a shot");
            Assert.IsTrue(game.Hud.CaughtPanel.activeSelf, "the caught panel should be showing");
            GameController.SeedOverride = null;

            yield return Tap(game.Hud.CaughtButton);

            Assert.AreNotEqual(seed, game.Level.Seed, "a restart must roll a new seed");
            Assert.AreEqual(lives, game.Run.Lives);
            Assert.AreEqual(Outcome.Playing, game.Sim.Outcome);
            Assert.IsFalse(game.Hud.CaughtPanel.activeSelf);
        }
    }
}
