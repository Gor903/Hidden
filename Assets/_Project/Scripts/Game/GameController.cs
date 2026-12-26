using System;
using System.Collections.Generic;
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
        const float CameraDepth = -10f;

        // Tests pin the next seed here; null means a fresh one on every attempt.
        public static ulong? SeedOverride;

        [SerializeField] HiddenConfig config;
        [SerializeField] TextAsset[] levelFiles;
        [SerializeField] TextAsset economyJson;
        [SerializeField] LevelView levelView;
        [SerializeField] ActorLayer actors;
        [SerializeField] StickInput stickInput;
        [SerializeField] StickView stickView;
        [SerializeField] KitInput kitInput;
        [SerializeField] KitHud kitHud;
        [SerializeField] Hud hud;
        [SerializeField] ShopScreen shop;
        [SerializeField] KitScreen kitScreen;
        [SerializeField] EscapedScreen escaped;
        [SerializeField] HomeController home;
        [SerializeField] Camera boardCamera;

        LevelDef[] levels;
        // Made when a level is first played; the later ones need the item numbers and a bigger solver.
        LevelGenerator[] generators;
        LevelList levelList;
        int current;
        Rng seedSource;
        ulong lastSeed;
        bool booted;
        float panelTimer;
        bool panelShown;
        // The kit is hidden behind the shop, which was opened from its plus.
        bool kitWaits;
        int screenWidth;
        int screenHeight;
        bool fixedScreen;
        float fittedAspect;
        CameraFrame frame;
        Vector2Int homeFitted;
        Rect homeFittedSafe;
        float buttonsDeadHeight;
        bool homeWasBlocked;

        LevelDef Def => levels[current];

        public GeneratedLevel Level { get; private set; }
        // The place in the list of the level that is or was played last, from 0.
        public int LevelIndex => current;
        public Run Run { get; private set; }
        public StealthSim Sim => Run?.Sim;
        public StickInput Stick => stickInput;
        public Hud Hud => hud;
        public ShopScreen Shop => shop;
        public ShopModel ShopModel { get; private set; }
        public PlayerSave Save { get; private set; }
        public KitModel KitModel { get; private set; }
        public IPurchaseService Purchases { get; private set; }
        public KitScreen KitScreen => kitScreen;
        public EscapedScreen Escaped => escaped;
        public KitHud KitHud => kitHud;
        public HomeController Home => home;
        public KitPad Pad => kitInput.Pad;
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
            if (Sim == null && !home.IsOpen) GoHome();
        }

        // Public so the editor frame capture, which has no play mode, can build the same state.
        public void Boot()
        {
            if (booted) return;
            booted = true;
            levels = Array.ConvertAll(levelFiles, file => JsonUtility.FromJson<LevelDef>(file.text));
            generators = new LevelGenerator[levels.Length];
            seedSource = new Rng((ulong)DateTime.UtcNow.Ticks);
            hud.Bind(current + 1, config.stealth.lives.count, config.view);
            hud.RestartRequested += RestartFromPanel;
            hud.ShopRequested += OpenShop;
            hud.KitRequested += OpenKit;
            hud.BackRequested += GoHomeFromPanel;
            escaped.Bind(current + 1);
            escaped.BackRequested += GoHomeFromPanel;

            ShopServices services = ShopServices.Create();
            var economy = JsonUtility.FromJson<EconomyDef>(economyJson.text);
            List<string> problems = economy.Validate();
            if (problems.Count > 0) throw new InvalidOperationException("The economy file is broken: " + string.Join("; ", problems));
            Save = new PlayerSave(services.Store, economy, services.Days);
            Save.Changed += ShowMoney;
            ShowMoney();
            Purchases = services.Purchases;
            ShopModel = new ShopModel(Save, Purchases);
            ShopModel.WornChanged += WearWhatIsWorn;
            WearWhatIsWorn();
            shop.Bind(ShopModel);
            KitModel = new KitModel(Save);
            kitScreen.Bind(KitModel);
            shop.Closed += ShopClosed;
            kitScreen.MoneyRequested += OpenMoneyFromKit;
            kitScreen.MoneyOnSale = () => ShopModel.SellsMoney;
            levelList = ListFor(Save);
            home.Bind(Save, services.Days, NextSeed(), levelList);
            home.Covered = () => Covered;
            home.MoneyOnSale = () => ShopModel.SellsMoney;
            home.MoneyRequested += OpenMoneyFromLevels;
            home.LevelRequested += Play;
            home.KitRequested += OpenKit;
            home.ShopRequested += OpenShop;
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

        // The list on a save of the caller's, for tests and captures.
        public LevelList ListFor(PlayerSave save) => new LevelList(levels, save, config.stealth.lives.count);

        public void Play(int index)
        {
            if (!levelList.CanPlay(index)) return;
            Choose(index);
            Restart();
        }

        // The level the next attempt is of; a seam for tests and captures, which start levels that are not open yet.
        public void Choose(int index)
        {
            Boot();
            current = index;
            hud.ShowLevel(index + 1);
            escaped.ShowLevel(index + 1);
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
            home.Close();
            ShowLevel(true);
            fittedAspect = 0f;
            long started = Stopwatch.GetTimestamp();
            LevelGenerator generator = generators[current] ?? (generators[current] = new LevelGenerator(Def, config.stealth, Save.Economy));
            UsedFallbackSeed = false;
            if (!generator.TryGenerate(seed, out GeneratedLevel level))
            {
                UsedFallbackSeed = true;
                seed = Def.fallbackSeed;
                if (!generator.TryGenerate(seed, out level))
                    throw new InvalidOperationException("The fallback seed of level '" + Def.id + "' does not generate a level.");
            }
            GenerationMilliseconds = (float)((Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency);

            lastSeed = seed;
            Level = level;
            Run = new Run(level, config.stealth, lives, new Kit(Save, Def.needs), new LevelPay(Save, Def, config.stealth.lives.count));
            kitInput.Pad.Bind(Run.Kit);
            kitHud.Bind(Run.Kit, kitInput.Pad);
            TeachTheStart();
            levelView.Build(level.Map);
            actors.Bind(Sim, level, Run.Weapon, Run.Loot);
            LetGo();
            hud.ShowLives(Run.Lives);
            hud.Hide();
            escaped.Hide();
            panelTimer = 0f;
            panelShown = false;
            ReadScreen();
            FitCamera();
            LayKit();
            DevLog(UsedFallbackSeed, level, GenerationMilliseconds);
        }

        // What the level hides comes first, then while the level is new what its items are for, or how stealing works.
        void TeachTheStart()
        {
            var lines = new List<string>();
            Loot loot = Run.Loot;
            if (loot.ThingWaits) lines.Add(Strings.Get(Strings.Key.HintThing, Roster.Name(Save.Help.Room), ThingCatalogue.Name(loot.Thing)));
            if (!Save.HasWon(Def.id) && Def.NeedsItems)
            {
                foreach (NeedDef need in Def.needs) lines.Add(Strings.Get(need.Item == KitItem.Jammer ? Strings.Key.HintNeedJammer : Strings.Key.HintNeedBottle));
            }
            else if (!Save.HasWon(Def.id))
            {
                lines.Add(Strings.Get(Strings.Key.HintSteal, Save.Economy.steal.min, Save.Economy.steal.max));
                lines.Add(Strings.Get(Strings.Key.HintStealTurns));
            }
            if (lines.Count > 0) kitHud.Teach(lines.ToArray());
        }

        void Update() => Frame(Time.deltaTime);

        // A finger that is still down through a pause must lift before it steers anything.
        void OnApplicationPause(bool paused)
        {
            if (paused && home.IsOpen) LetGo();
        }

        bool Covered => shop.IsOpen || kitScreen.IsOpen;

        // Nothing is read or moved behind a full screen; public so a test can run a frame without play mode.
        public void Frame(float dt)
        {
            if (home.IsOpen)
            {
                HomeFrame(dt);
                return;
            }
            if (Sim == null || Covered) return;
            ReadScreen();
            FitCamera();
            LayKit();
            bool playing = Sim.Outcome == Outcome.Playing;
            Vec2 stick = stickInput.Poll(screenWidth, screenHeight, playing, kitInput.Pad);
            kitInput.Poll(playing);
            UseItems();
            Advance(stick, dt);
        }

        // Only the prison and an end-of-run screen lead here, so a level is never left halfway.
        public void OpenShop() => OpenShopAt(null);

        bool OpenShopAt(ShopTab tab)
        {
            if (!CanOpenFullScreen) return false;
            shop.Open(tab);
            return true;
        }

        // The kit is hidden, not closed, so its pick stays and the shop's close brings it back.
        void OpenMoneyFromKit()
        {
            if (!ShopModel.SellsMoney) return;
            kitWaits = true;
            kitScreen.Hide();
            if (OpenShopAt(ShopTab.Money)) return;
            kitWaits = false;
            kitScreen.Open();
        }

        // The list hid itself before asking, and comes back at once when the shop cannot open.
        void OpenMoneyFromLevels()
        {
            if (!ShopModel.SellsMoney || !OpenShopAt(ShopTab.Money)) home.BackToLevels();
        }

        void ShopClosed()
        {
            if (kitWaits)
            {
                kitWaits = false;
                kitScreen.Open();
                return;
            }
            home.BackToLevels();
        }

        public void OpenKit()
        {
            if (CanOpenFullScreen) kitScreen.Open();
        }

        bool CanOpenFullScreen => !Covered && (panelShown || home.CanLeave);

        // The way back from a level, a lost one or a won one; the sim and its letters are kept, only the level goes.
        public void GoHome()
        {
            Boot();
            Run = null;
            Level = null;
            panelShown = false;
            hud.Hide();
            escaped.Hide();
            ShowLevel(false);
            LetGo();
            home.Open();
            fittedAspect = 0f;
            homeFitted = Vector2Int.zero;
            homeWasBlocked = true;
            ReadScreen();
            FitHome();
        }

        // For the editor capture, which has no frames: the camera for a new screen size while the prison is open.
        public void LayHome()
        {
            ReadScreen();
            FitHome();
        }

        void GoHomeFromPanel()
        {
            if (!Covered) GoHome();
        }

        // The level's objects stay built but sleep, so nothing of it runs or draws behind the prison.
        void ShowLevel(bool shown)
        {
            levelView.gameObject.SetActive(shown);
            actors.gameObject.SetActive(shown);
            kitHud.gameObject.SetActive(shown);
            hud.SetShown(shown);
        }

        void HomeFrame(float dt)
        {
            if (Covered || home.Blocked || home.Sim.State != PrisonState.Walking)
            {
                LetGo();
                homeWasBlocked = true;
                stickView.Refresh(stickInput.Stick, screenWidth);
                return;
            }
            ReadScreen();
            FitHome();
            if (homeWasBlocked)
            {
                stickInput.Absorb();
                homeWasBlocked = false;
            }
            Vec2 stick = stickInput.Poll(screenWidth, screenHeight, true, null, buttonsDeadHeight);
            HomeAdvance(stick, dt);
        }

        // One frame of the prison: Update calls it with the real stick and time, a test or the editor capture with scripted ones.
        public void HomeAdvance(Vec2 stick, float dt)
        {
            dt = Math.Min(dt, config.stealth.move.maxTick);
            home.Tick(stick, dt);
            stickView.Refresh(stickInput.Stick, screenWidth);
        }

        // The camera that puts the prison's block where the home screen leaves room for it; only when the screen changed.
        void FitHome()
        {
            if (screenHeight <= 0) return;
            Rect safe = fixedScreen ? new Rect(0f, 0f, screenWidth, screenHeight) : Screen.safeArea;
            var size = new Vector2Int(screenWidth, screenHeight);
            if (size == homeFitted && safe == homeFittedSafe) return;
            homeFitted = size;
            homeFittedSafe = safe;
            var layout = new HomeLayout(safe.width, safe.height);
            CameraFrame fit = layout.Camera(screenWidth, screenHeight, safe.x, safe.y);
            boardCamera.orthographicSize = fit.OrthographicSize;
            boardCamera.transform.position = new Vector3(fit.CenterX, fit.CenterY, CameraDepth);
            buttonsDeadHeight = safe.y + layout.ButtonsHeight;
        }

        void ShowMoney()
        {
            hud.ShowMoney(Save.Money);
            escaped.ShowMoney(Save.Money);
            home.ShowMoney(Save.Money);
        }

        void UseItems()
        {
            if (kitInput.Pad.TryTakeThrow(out int thrown, out Vec2 aim)) Throw(thrown, aim);
            if (kitInput.Pad.TryTakeTap(out int tapped)) Tap(tapped);
        }

        // Both are public so a test and the editor capture can use an item without a finger.
        public void Throw(int slot, Vec2 aim)
        {
            if (Run.Kit.Left(slot) <= 0) return;
            Vec2 to = Run.ThrowLanding(slot, aim);
            if (Run.Throw(slot, aim)) actors.Throw(to);
        }

        public void Tap(int slot)
        {
            if (Run.Kit.Left(slot) <= 0) return;
            KitItem item = Run.Kit.ItemIn(slot);
            if (Run.Tap(slot, out int guard)) actors.Use(item, guard);
            else kitHud.Say(WhyNot(item));
        }

        string WhyNot(KitItem item)
        {
            switch (item)
            {
                case KitItem.Jammer: return Sim.Jammed ? Strings.Key.HintJammed : Strings.Key.HintNoCamera;
                case KitItem.Knife: return Strings.Key.HintKnife;
                case KitItem.Gun: return Strings.Key.HintGun;
                default: return Strings.Key.HintShock;
            }
        }

        void LetGo()
        {
            stickInput.Cancel();
            kitInput.Cancel();
        }

        void WearWhatIsWorn()
        {
            actors.Wear(ShopModel.Worn);
            escaped.Wear(ShopModel.Worn);
            home.Wear(ShopModel.Worn);
        }

        // A key press can still reach the panel's button while a screen covers it.
        void RestartFromPanel()
        {
            if (Covered) return;
            if (levelList.CanPlay(current))
            {
                Restart();
                return;
            }
            GoHome();
            home.OpenLevels();
        }

        // One frame of the game: Update calls it with the real stick and time, the editor capture with scripted ones.
        public void Advance(Vec2 stick, float dt)
        {
            dt = Math.Min(dt, config.stealth.move.maxTick);
            bool wasOver = Run.Over;
            StealthSim before = Sim;
            bool wasPlaying = before.Outcome == Outcome.Playing;
            Loot loot = Run.Loot;
            int thefts = loot.Thefts;
            bool envelopeTaken = loot.EnvelopeTaken;
            bool thingTaken = loot.ThingTaken;
            Run.Tick(stick, dt);
            if (Sim != before)
            {
                actors.Bind(Sim, Level, Run.Weapon, loot);
                LetGo();
                hud.ShowLives(Run.Lives);
            }
            else if (wasPlaying && Sim.Outcome != Outcome.Playing)
            {
                LetGo();
                hud.ShowLives(Run.Lives);
            }

            ShowLoot(loot, thefts, envelopeTaken, thingTaken);

            if (wasOver)
            {
                panelTimer += dt;
                float delay = Sim.Outcome == Outcome.Shot ? config.view.shotPanelDelaySeconds : config.view.panelDelaySeconds;
                if (!panelShown && panelTimer >= delay)
                {
                    panelShown = true;
                    if (Sim.Outcome == Outcome.Won) escaped.Show(Run.Reward, ThingLine(loot));
                    else hud.Show(Sim.Outcome);
                }
            }

            actors.Refresh(Sim, dt);
            stickView.Refresh(stickInput.Stick, screenWidth);
            FitCamera();
            LayKit();
            KitPad pad = kitInput.Pad;
            if (pad.Aiming && Run.Kit.Left(pad.HeldSlot) > 0)
            {
                Vec2 to = Run.ThrowLanding(pad.HeldSlot, pad.Aim);
                actors.Thrown.ShowAim(Sim.PlayerPosition, to);
                actors.Aim(Run.Kit.ItemIn(pad.HeldSlot), to);
            }
            else
            {
                actors.Thrown.HideAim();
                actors.StopAiming();
            }
            kitHud.Refresh(Run, actors.Thrown, frame, screenWidth, screenHeight, dt);
        }

        // The win's extra line, for a thing he escaped with; null when there is none.
        string ThingLine(Loot loot) =>
            loot.ThingTaken ? Strings.Get(Strings.Key.EscapedThing, ThingCatalogue.Name(loot.Thing), Roster.Name(Save.Help.Room)) : null;

        // A theft shows over an envelope taken on the same tick, since it is the rarer.
        void ShowLoot(Loot loot, int thefts, bool envelopeTaken, bool thingTaken)
        {
            KitViewConfig look = config.view.kit;
            if (loot.Thefts != thefts)
            {
                BillPath path = actors.Rob(loot.LastGuard);
                kitHud.ShowGain(loot.LastAmount, path.Chip);
            }
            else if (loot.EnvelopeTaken && !envelopeTaken)
            {
                actors.TakeEnvelope();
                kitHud.ShowGain(loot.EnvelopeWorth, Level.Envelope.Value.Center + new Vec2(0f, look.chipRise));
            }
            if (loot.ThingTaken && !thingTaken) kitHud.Teach(Strings.Get(Strings.Key.GotThing, ThingCatalogue.Name(loot.Thing)));
        }

        public void FitCamera()
        {
            if (screenHeight <= 0 || Level == null) return;
            float aspect = (float)screenWidth / screenHeight;
            if (aspect == fittedAspect) return;
            fittedAspect = aspect;
            frame = CameraFit.Compute(Level.Map.Width, Level.Map.Height, aspect, config.view.topBarFraction);
            boardCamera.orthographicSize = frame.OrthographicSize;
            boardCamera.transform.position = new Vector3(frame.CenterX, frame.CenterY, CameraDepth);
        }

        void LayKit()
        {
            if (screenHeight <= 0) return;
            kitHud.Lay(screenWidth, screenHeight, fixedScreen ? new Rect(0f, 0f, screenWidth, screenHeight) : Screen.safeArea, frame);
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
