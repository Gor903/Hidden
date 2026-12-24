using System;
using System.Diagnostics;
using System.IO;
using Hidden.Core;
using Hidden.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Pose = Hidden.Core.Pose;

namespace Hidden.Editor
{
    // Renders the Game scene to PNGs without play mode, for a visual check; the log marker is what tools/bootstrap.sh trusts.
    public static class FrameCapture
    {
        public const string OkMarker = "[Hidden] FRAMES OK";
        public const string EnvArtifacts = "HIDDEN_ARTIFACTS";

        const int Width = 1080;
        const int Height = 1920;
        const int TallHeight = 2400;
        const int DepthBits = 24;
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int WarmUpTicks = 30;
        const int SettleTicks = 20;
        const int HideSettleTicks = 40;
        const int WalkToShadowTicks = 2000;
        const int MaxForceTicks = 400;
        const int MaxAimTicks = 1000;
        const int TracerTicks = 2;
        const int FallTicks = 23;
        const int UiSortingOrder = 10000;
        const int GenerationSamples = 200;
        const float ThumbRowFraction = 0.25f;
        const float ThumbColumnFraction = 0.3f;
        const float DragPush = 0.6f;
        static readonly float[] StandInDistances = { 1.5f, 1f, 2f, 2.5f, 0.8f };
        static readonly float[] StandInSides = { 1f, -1f };
        static readonly Vec2 DragDirection = new Vec2(0.6f, 0.8f);

        [MenuItem("Hidden/Capture Frames")]
        public static void CICapture()
        {
            try
            {
                Capture();
                Debug.Log(OkMarker);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static string OutputDirectory()
        {
            string root = Environment.GetEnvironmentVariable(EnvArtifacts);
            if (string.IsNullOrEmpty(root))
                root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop/games/game-artifacts/Hidden");
            return Path.Combine(root, "screenshots");
        }

        static void Capture()
        {
            string directory = OutputDirectory();
            Directory.CreateDirectory(directory);

            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            var controller = Object.FindAnyObjectByType<GameController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            Camera camera = Camera.main;

            // An overlay canvas is not part of a camera's picture, so the capture draws it through the camera instead.
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 1f;
            canvas.sortingOrder = UiSortingOrder;
            canvas.GetComponent<CanvasScaler>().enabled = false;

            Measure();

            controller.UseFixedScreen(Width, Height);
            controller.Boot();

            controller.StartAttempt(Seed);
            Walk(controller, Width, Height);
            Save(directory, "01-calm", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            Provoke(controller, OfficerState.Suspicious);
            Save(directory, "02-suspicious", Width, Height, canvas, camera);

            Provoke(controller, OfficerState.Alert);
            Save(directory, "03-alert", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            controller.Hud.Show(Outcome.Caught);
            Save(directory, "04-caught", Width, Height, canvas, camera);

            controller.Hud.Show(Outcome.Won);
            Save(directory, "05-escaped", Width, Height, canvas, camera);

            controller.Hud.Hide();
            controller.UseFixedScreen(Width, TallHeight);
            controller.StartAttempt(Seed);
            Walk(controller, Width, TallHeight);
            Save(directory, "06-calm-9x20", Width, TallHeight, canvas, camera);

            controller.UseFixedScreen(Width, Height);
            controller.StartAttempt(Seed);
            Hide(controller);
            Save(directory, "07-hidden", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            Shoot(controller);
            Save(directory, "08-aiming", Width, Height, canvas, camera);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            for (int i = 0; i < TracerTicks; i++) controller.Advance(Vec2.Zero, Tick);
            Save(directory, "09-shot", Width, Height, canvas, camera);
            for (int i = 0; i < FallTicks; i++) controller.Advance(Vec2.Zero, Tick);
            Save(directory, "13-down", Width, Height, canvas, camera);

            CaptureSheets(directory, controller, canvas, camera);
        }

        // Sends the officer to a player who stands still, and stops once the gun is up.
        static void Shoot(GameController controller)
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxAimTicks && !officer.Aiming; i++) controller.Advance(Vec2.Zero, Tick);
            for (int i = 0; i < SettleTicks; i++) controller.Advance(Vec2.Zero, Tick);
            if (!officer.Aiming) throw new InvalidOperationException("The officer never aimed.");
        }

        // A few ticks with the thumb down so the stick shows and the player has left the start cell.
        static void Walk(GameController controller, int width, int height)
        {
            FloatingStick stick = controller.Stick.Stick;
            var screen = new Vec2(width, height);
            var origin = new Vec2(width * ThumbColumnFraction, height * ThumbRowFraction);
            if (stick.Active) stick.Release();
            if (!stick.Press(origin, screen)) throw new InvalidOperationException("The capture thumb is outside the thumb zone.");
            float radius = width * new StealthConfig().stick.radiusScreenWidth;
            stick.Drag(origin + DragDirection * (radius * DragPush));
            for (int i = 0; i < WarmUpTicks; i++) controller.Advance(stick.Value, Tick);
        }

        // Ticks the officer against a stand-in player kept beside his cone for a "?" and inside it for a "!", until the officer's own rules reach the wanted state.
        static void Provoke(GameController controller, OfficerState wanted)
        {
            StealthSim sim = controller.Sim;
            Officer officer = sim.Officers[0];
            ViewField field = FirstPatrolView(controller.Level);
            float beside = wanted == OfficerState.Suspicious ? (field.Focus.HalfAngle + field.Peripheral.HalfAngle) / 2f : 0f;

            for (int i = 0; i < MaxForceTicks && officer.State != wanted; i++)
                officer.Tick(FindStandIn(controller.Level.Map, officer.Pose, field, beside, sim.PlayerPosition), 1f, Tick);
            if (officer.State != wanted) throw new InvalidOperationException("The officer never reached " + wanted + ".");
            // Normal ticks, so badges and poses have had time to grow to the size a player sees.
            for (int i = 0; i < SettleTicks; i++) controller.Advance(controller.Stick.Stick.Value, Tick);
        }

        // Walks into the nearest shadow and stands still there, which is the only way to be hidden.
        static void Hide(GameController controller)
        {
            GridMap map = controller.Level.Map;
            if (!ScriptedWalk.TryNearestShadow(map, Cell.Of(controller.Sim.PlayerPosition), out Cell shadow))
                throw new InvalidOperationException("The level has no reachable shadow.");
            if (!ScriptedWalk.WalkTo(controller, shadow, WalkToShadowTicks, Tick))
                throw new InvalidOperationException("The scripted walk did not reach the shadow at " + shadow + ".");
            for (int i = 0; i < HideSettleTicks; i++) controller.Advance(Vec2.Zero, Tick);
            if (!controller.Sim.Hidden) throw new InvalidOperationException("The player stands in shadow but is not hidden.");
        }

        // The sheets are drawn on their own, with the game and its canvas switched off.
        static void CaptureSheets(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath);
            var art = AssetDatabase.LoadAssetAtPath<FigureArtSet>(FigureArtBuilder.SetPath);
            var disc = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.DiscPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.SquarePath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.SpriteMaterialPath);
            controller.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);

            string[] names = { "10-sheet-prisoner", "11-sheet-officer", "12-sheet-camera" };
            AnimationSheet.Who[] who = { AnimationSheet.Who.Prisoner, AnimationSheet.Who.Officer, AnimationSheet.Who.Camera };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject sheet = AnimationSheet.Build(who[i], art, config.view, disc, square, material, camera);
                try
                {
                    Save(directory, names[i], AnimationSheet.WidthPixels, AnimationSheet.HeightPixels(who[i]), canvas, camera);
                }
                finally
                {
                    Object.DestroyImmediate(sheet);
                }
            }
        }

        static ViewField FirstPatrolView(GeneratedLevel level)
        {
            foreach (EnemySpec enemy in level.Enemies)
                if (enemy.Kind == EnemyKind.Patrol) return enemy.View;
            throw new InvalidOperationException("The level has no officer.");
        }

        static Vec2 FindStandIn(GridMap map, Pose pose, ViewField field, float beside, Vec2 fallback)
        {
            foreach (float distance in StandInDistances)
            {
                foreach (float side in StandInSides)
                {
                    Vec2 point = pose.Position + Vec2.FromDegrees(pose.Facing + side * beside) * distance;
                    if (Vision.Exposure(map, pose, field, point, 1f) > 0f) return point;
                }
            }
            return fallback;
        }

        static void Save(string directory, string name, int width, int height, Canvas canvas, Camera camera)
        {
            // Mirrors the scaler's match-both-axes rule at the reference size, since the scaler cannot run here.
            canvas.scaleFactor = Mathf.Pow(2f, 0.5f * (Mathf.Log(width / 1080f, 2f) + Mathf.Log(height / 1920f, 2f)));

            var target = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32);
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                // Edit mode has no player loop, which is what normally applies each sorting group's order.
                SortingGroup.UpdateAllSortingGroups();
                // The first pass lets the canvas size itself to the target; the second is the one kept.
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();

                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                picture.Apply();
                string path = Path.Combine(directory, name + ".png");
                File.WriteAllBytes(path, picture.EncodeToPNG());
                Debug.Log("[Hidden] frame " + name + " " + width + "x" + height + " -> " + path);
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(picture);
            }
        }

        // Generation time on this machine's editor runtime, which is not the phone's; the phone figure needs a device run.
        static void Measure()
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath);
            var generator = new LevelGenerator(LevelBuilder.Level01(), config.stealth);
            var seeds = new Rng(1);
            double total = 0;
            double worst = 0;
            int failures = 0;
            int attempts = 0;
            generator.TryGenerate(Seed, out _);
            for (int i = 0; i < GenerationSamples; i++)
            {
                long started = Stopwatch.GetTimestamp();
                bool ok = generator.TryGenerate(seeds.NextULong(), out GeneratedLevel level);
                double ms = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
                total += ms;
                worst = Math.Max(worst, ms);
                if (ok) attempts += level.Attempts;
                else failures++;
            }
            Debug.Log("[Hidden] generation over " + GenerationSamples + " random seeds: mean " + (total / GenerationSamples).ToString("F2") +
                      " ms, worst " + worst.ToString("F2") + " ms, mean attempts " + ((double)attempts / (GenerationSamples - failures)).ToString("F2") +
                      ", failures " + failures);
        }
    }
}
