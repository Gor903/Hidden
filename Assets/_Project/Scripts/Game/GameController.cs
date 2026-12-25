using System;
using System.Diagnostics;
using Hidden.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Hidden.Game
{
    // Glue only: it passes input and time into the Core sim and hands the state to the views; no rule lives here.
    public sealed class GameController : MonoBehaviour
    {
        const int TargetFrameRate = 60;
        const int FirstLevelNumber = 1;
        const float CameraDepth = -10f;

        // Tests pin the next seed here; null means a fresh one on every attempt.
        public static ulong? SeedOverride;

        [SerializeField] HiddenConfig config;
        [SerializeField] TextAsset levelJson;
        [SerializeField] LevelView levelView;
        [SerializeField] ActorLayer actors;
        [SerializeField] StickInput stickInput;
        [SerializeField] StickView stickView;
        [SerializeField] Hud hud;
        [SerializeField] ShopScreen shop;
        [SerializeField] Camera boardCamera;

        LevelDef def;
        LevelGenerator generator;
        Rng seedSource;
        ulong lastSeed;
        bool booted;
        float panelTimer;
        bool panelShown;
        int screenWidth;
        int screenHeight;
        bool fixedScreen;
        float fittedAspect;

        public GeneratedLevel Level { get; private set; }
        public Run Run { get; private set; }
        public StealthSim Sim => Run?.Sim;
        public StickInput Stick => stickInput;
        public Hud Hud => hud;
        public ShopScreen Shop => shop;
        public ShopModel ShopModel { get; private set; }
        public float GenerationMilliseconds { get; private set; }
        public bool UsedFallbackSeed { get; private set; }

        void Awake()
        {
            // VSync off so the explicit target governs pacing instead of the display's refresh rate.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
            Boot();
        }

        void Start()
        {
            if (Sim == null) StartAttempt(NextSeed());
        }

        // Public so the editor frame capture, which has no play mode, can build the same state.
        public void Boot()
        {
            if (booted) return;
            booted = true;
            def = JsonUtility.FromJson<LevelDef>(levelJson.text);
            generator = new LevelGenerator(def, config.stealth);
            seedSource = new Rng((ulong)DateTime.UtcNow.Ticks);
            hud.Bind(FirstLevelNumber, config.stealth.lives.count, config.view);
            hud.RestartRequested += RestartFromPanel;
            hud.ShopRequested += OpenShop;

            ShopServices services = ShopServices.Create();
            ShopModel = new ShopModel(services.Store, services.Purchases);
            ShopModel.WornChanged += WearWhatIsWorn;
            WearWhatIsWorn();
            shop.Bind(ShopModel);
        }

        public void UseFixedScreen(int width, int height)
        {
            fixedScreen = true;
            screenWidth = width;
            screenHeight = height;
        }

        void ReadScreen()
        {
            if (fixedScreen) return;
            screenWidth = Screen.width;
            screenHeight = Screen.height;
        }

        public void Restart() => StartAttempt(NextSeed());

        ulong NextSeed()
        {
            if (SeedOverride.HasValue) return SeedOverride.Value;
            ulong seed;
            do seed = seedSource.NextULong();
            while (seed == lastSeed);
            return seed;
        }

        public void StartAttempt(ulong seed) => StartAttempt(seed, config.stealth.lives.count);

        // The lives argument is the seam for tests and captures; the game always starts with the configured count.
        public void StartAttempt(ulong seed, int lives)
        {
            Boot();
            long started = Stopwatch.GetTimestamp();
            UsedFallbackSeed = false;
            if (!generator.TryGenerate(seed, out GeneratedLevel level))
            {
                UsedFallbackSeed = true;
                seed = def.fallbackSeed;
                if (!generator.TryGenerate(seed, out level))
                    throw new InvalidOperationException("The fallback seed of level '" + def.id + "' does not generate a level.");
            }
            GenerationMilliseconds = (float)((Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency);

            lastSeed = seed;
            Level = level;
            Run = new Run(level, config.stealth, lives);
            levelView.Build(level.Map);
            actors.Bind(Sim, level, Run.Weapon);
            stickInput.Cancel();
            hud.ShowLives(Run.Lives);
            hud.Hide();
            panelTimer = 0f;
            panelShown = false;
            ReadScreen();
            FitCamera();
            DevLog(UsedFallbackSeed, level, GenerationMilliseconds);
        }

        void Update() => Frame(Time.deltaTime);

        // Nothing is read or moved behind the shop; public so a test can run a frame without play mode.
        public void Frame(float dt)
        {
            if (Sim == null || shop.IsOpen) return;
            ReadScreen();
            Advance(stickInput.Poll(screenWidth, screenHeight, Sim.Outcome == Outcome.Playing), dt);
        }

        // Only an end-of-run panel leads here, so a level is never left halfway.
        public void OpenShop()
        {
            if (panelShown && !shop.IsOpen) shop.Open();
        }

        void WearWhatIsWorn() => actors.Wear(ShopModel.Worn);

        // A key press can still reach the panel's button while the shop covers it.
        void RestartFromPanel()
        {
            if (!shop.IsOpen) Restart();
        }

        // One frame of the game: Update calls it with the real stick and time, the editor capture with scripted ones.
        public void Advance(Vec2 stick, float dt)
        {
            dt = Math.Min(dt, config.stealth.move.maxTick);
            bool wasOver = Run.Over;
            StealthSim before = Sim;
            bool wasPlaying = before.Outcome == Outcome.Playing;
            Run.Tick(stick, dt);
            if (Sim != before)
            {
                actors.Bind(Sim, Level, Run.Weapon);
                stickInput.Cancel();
                hud.ShowLives(Run.Lives);
            }
            else if (wasPlaying && Sim.Outcome != Outcome.Playing)
            {
                stickInput.Cancel();
                hud.ShowLives(Run.Lives);
            }

            if (wasOver)
            {
                panelTimer += dt;
                float delay = Sim.Outcome == Outcome.Shot ? config.view.shotPanelDelaySeconds : config.view.panelDelaySeconds;
                if (!panelShown && panelTimer >= delay)
                {
                    panelShown = true;
                    hud.Show(Sim.Outcome);
                }
            }

            actors.Refresh(Sim, dt);
            stickView.Refresh(stickInput.Stick, screenWidth);
            FitCamera();
        }

        public void FitCamera()
        {
            if (screenHeight <= 0 || Level == null) return;
            float aspect = (float)screenWidth / screenHeight;
            if (aspect == fittedAspect) return;
            fittedAspect = aspect;
            CameraFrame frame = CameraFit.Compute(Level.Map.Width, Level.Map.Height, aspect, config.view.topBarFraction);
            boardCamera.orthographicSize = frame.OrthographicSize;
            boardCamera.transform.position = new Vector3(frame.CenterX, frame.CenterY, CameraDepth);
        }

        // The seed is a debugging aid: it is written only in the editor and development builds, never in a release.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        static void DevLog(bool fallback, GeneratedLevel level, float milliseconds)
        {
            Debug.Log("[Hidden] seed " + level.Seed + (fallback ? " (fallback)" : "") + ", attempts " + level.Attempts +
                      ", generated in " + milliseconds.ToString("F2") + " ms");
        }
    }
}
