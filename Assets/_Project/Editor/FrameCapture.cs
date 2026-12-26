using System;
using System.Collections.Generic;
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
        const int ShockTicks = 2;
        const int StunTicks = 36;
        const int MaxStunTicks = 400;
        const int BleedTicks = 51;
        const int MaxPanelTicks = 600;
        const int SequenceEvery = 3;
        const int SequenceTailTicks = 24;
        const int BottleSequenceTicks = 240;
        const int MaxSequenceTicks = 1200;
        const string SequenceFolder = "sequence";
        const int UiSortingOrder = 10000;
        const int GenerationSamples = 200;
        const float ThumbRowFraction = 0.25f;
        const float ThumbColumnFraction = 0.3f;
        const float DragPush = 0.6f;
        const int FacingTicks = 30;
        const int MaxFacingSeeds = 12;
        const float FacingMinMoved = 0.3f;
        const int ZoomPixels = 720;
        const float ZoomHalfHeight = 0.9f;
        const float ZoomRise = 0.5f;
        const string ZoomSuffix = "-zoom";
        static readonly float[] StandInDistances = { 1.5f, 1f, 2f, 2.5f, 0.8f };
        static readonly float[] StandInSides = { 1f, -1f };
        static readonly float[] BackAway = { 0f, 1f };
        static readonly Vec2 DragDirection = new Vec2(0.6f, 0.8f);

        // The look of the worn pictures and the dressed sheet: his tone, clothes, cap and every extra.
        static readonly string[] DressedIds =
        {
            "skin_tone_4", "outfit_guard", "cap_red", "extra_gold_chain", "extra_gold_bracelet", "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses",
        };

        static readonly string[] NinjaIds =
        {
            "skin_tone_5", "outfit_ninja", "extra_gold_chain", "extra_gold_bracelet", "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses",
        };

        const int HomeWaitTicks = 2400;
        const int MinHomeLetters = 3;
        const int LastLevel = 3;
        const int GiftDay = 2;
        const float GiftWalkPush = 0.5f;
        const string GiftSave = "1|money=cash:95|gift=day:1,next:2";
        const string HomeLevelId = "level01";
        // His gift for today is taken, so no envelope lies on his bed.
        const string AsksMoney = "1|money=cash:95|gift=day:1,next:2";
        const int GiftTakenDay = 1;
        const string FoundRadio = AsksMoney + "|help=who:nico,what:radio,where:" + HomeLevelId + ",pay:40,found:1";
        const string LoanToPay = AsksMoney + "|loan=who:tom,lent:50,back:55,left:0,pays:1";
        const string LoanToLie = AsksMoney + "|loan=who:slick,lent:50,back:75,left:0,pays:0";
        const int NicoRoom = 1;
        const int TomRoom = 2;
        const int SlickRoom = 3;
        const int DocRoom = 4;
        const int MostAskTries = 400;
        const int ThingStandOff = 2;
        const int MostHomeTicks = 6000;
        const int MostFirstSeeds = 200;
        const int SortedForPicture = 7;
        const float SettleSeconds = 5f;
        const int CookedForPicture = 6;
        const int WashedForPicture = 3;
        const int MoppedForPicture = 5;
        const int StampedForPicture = 5;
        const int ShelvedForPicture = 4;
        const int WateredForPicture = 3;
        const string MoneySave = "1|money=cash:95";
        const string KitSave = "1|money=cash:350,bottle:2,shock:1,take:bottle.shock";
        const int CaptureMoney = 3000;
        const int MaxCatchUpTicks = 1500;
        const int StealTicks = 25;
        const int StealSequenceTicks = 90;
        const int CaptureUnseen = 30;
        const int CaptureHearts = 20;
        const int CaptureFast = 15;
        const float CaptureFastSeconds = 30f;
        const int CaptureEnvelope = 25;
        const int CaptureStolen = 35;
        const int PoseTicks = 8;
        const int ItemSequenceTicks = 150;
        const float SmokeThrowShare = 0.5f;
        const int CaptureFinger = 1;
        static readonly Vec2 CaptureDrag = new Vec2(210f, 300f);

        // What the shop pictures have been bought, so the fifth shows the Take off button and the On tags.
        const string BoughtSave = "1|owned=skin_tone_3,outfit_gold,cap_gold,extra_sunglasses|worn=skin_tone_3,outfit_gold,cap_gold,extra_sunglasses";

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

            SetScreen(controller, canvas, Width, Height);
            controller.Boot();

            CaptureHomeStart(directory, controller, canvas, camera);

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

            controller.Hud.Hide();
            controller.Escaped.Show(FiveRewards());
            Save(directory, "05-escaped", Width, Height, canvas, camera, null, null, controller.Escaped);
            controller.Escaped.Hide();

            SetScreen(controller, canvas, Width, TallHeight);
            controller.StartAttempt(Seed);
            Walk(controller, Width, TallHeight);
            Save(directory, "06-calm-9x20", Width, TallHeight, canvas, camera);

            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            Hide(controller);
            Save(directory, "07-hidden", Width, Height, canvas, camera);

            controller.StartAttempt(Seed, 1);
            Shoot(controller);
            Save(directory, "08-aiming", Width, Height, canvas, camera);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            for (int i = 0; i < TracerTicks; i++) controller.Advance(Vec2.Zero, Tick);
            Save(directory, "09-shot", Width, Height, canvas, camera);
            for (int i = 0; i < FallTicks; i++) controller.Advance(Vec2.Zero, Tick);
            Save(directory, "13-down", Width, Height, canvas, camera);

            CaptureLives(directory, controller, canvas, camera);
            CaptureShop(directory, controller, canvas, camera);
            CaptureWorn(directory, controller, canvas, camera);
            CaptureKit(directory, controller, canvas, camera);
            CaptureItems(directory, controller, canvas, camera);
            CaptureLoot(directory, controller, canvas, camera);
            CaptureEnds(directory, controller, canvas, camera);
            CaptureHome(directory, controller, canvas, camera);
            // Last, because the sheets switch the game and its canvas off.
            CaptureSheets(directory, controller, canvas, camera);
        }

        // The prison as it first shows on a new phone: his own cell, no request yet and the guard on his way.
        static void CaptureHomeStart(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            SetScreen(controller, canvas, Width, TallHeight);
            controller.GoHome();
            Ticks(controller, WarmUpTicks, home: true);
            Save(directory, "home-start", Width, TallHeight, canvas, camera, home: home);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            Save(directory, "home-start-9x16", Width, Height, canvas, camera, home: home);
        }

        // The lost and the won end screens in both shapes; they changed with the way back to the prison.
        static void CaptureEnds(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            foreach (int height in new[] { TallHeight, Height })
            {
                string suffix = height == Height ? "-9x16" : "";
                SetScreen(controller, canvas, Width, height);
                controller.StartAttempt(Seed);
                controller.Hud.Show(Outcome.Caught);
                Save(directory, (height == Height ? "59" : "58") + "-caught" + suffix, Width, height, canvas, camera);
                controller.Hud.Hide();
                controller.Escaped.Show(FiveRewards());
                Save(directory, (height == Height ? "61" : "60") + "-escaped" + suffix, Width, height, canvas, camera, null, null, controller.Escaped);
                controller.Escaped.Hide();
            }
        }

        // The prison forty seconds in, the guard seeing him, the jobs and the laundry, and the two walks as sequences.
        static void CaptureHome(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            SetScreen(controller, canvas, Width, TallHeight);
            controller.GoHome();
            Ticks(controller, HomeWaitTicks, home: true);
            if (home.Sim.Letters.Count < MinHomeLetters) throw new InvalidOperationException("Only " + home.Sim.Letters.Count + " requests after forty seconds.");
            Walk(controller, PrisonScript.ToCorridor(home.Sim), "the corridor");
            Pair(directory, "50-home", "51-home-9x16", controller, canvas, camera, home);

            for (int i = 0; i < MostHomeTicks && home.Sim.State == PrisonState.Walking; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            if (home.Sim.State != PrisonState.Seen) throw new InvalidOperationException("The guard never saw him.");
            Pair(directory, "52-seen", "53-seen-9x16", controller, canvas, camera, home);
            home.Screen.OkButton.onClick.Invoke();

            home.Screen.JobsButton.onClick.Invoke();
            Pair(directory, "54-jobs", "55-jobs-9x16", controller, canvas, camera, home);

            CaptureJob(directory, "56-laundry", "57-laundry-9x16", JobCatalogue.Laundry, SortedForPicture, controller, canvas, camera);
            CaptureJob(directory, "109-mail-room", "110-mail-room-9x16", JobCatalogue.MailRoom, SortedForPicture, controller, canvas, camera);
            CaptureJob(directory, "111-cooking", "112-cooking-9x16", JobCatalogue.Cooking, CookedForPicture, controller, canvas, camera);
            CaptureJob(directory, "113-dishes", "114-dishes-9x16", JobCatalogue.Dishes, WashedForPicture, controller, canvas, camera);
            CaptureJob(directory, "115-cleaning", "116-cleaning-9x16", JobCatalogue.Cleaning, MoppedForPicture, controller, canvas, camera);
            CaptureJob(directory, "119-workshop", "120-workshop-9x16", JobCatalogue.Workshop, StampedForPicture, controller, canvas, camera);
            CaptureJob(directory, "121-library", "122-library-9x16", JobCatalogue.Library, ShelvedForPicture, controller, canvas, camera);
            CaptureJob(directory, "123-garden", "124-garden-9x16", JobCatalogue.Garden, WateredForPicture, controller, canvas, camera);
            home.Jobs.WorkButton(JobCatalogue.Dishes).onClick.Invoke();
            home.Job.Step(home.Task.ClockSeconds);
            Pair(directory, "117-time-ran-out", "118-time-ran-out-9x16", controller, canvas, camera, home);
            home.Job.BackButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Garden).onClick.Invoke();
            home.Job.Step(home.Task.ClockSeconds);
            Pair(directory, "125-plant-dried", "126-plant-dried-9x16", controller, canvas, camera, home);
            home.Job.BackButton.onClick.Invoke();
            home.Jobs.BackButton.onClick.Invoke();

            CaptureHomeSequences(directory, controller, canvas, camera);
            CaptureGift(directory, controller, canvas, camera);
        }

        // So much is done, and the next thing is in his fingers over where it belongs.
        static void HoldTheNext(JobScreen screen, int done)
        {
            // Only once, since a plant would dry while a second picture settles.
            if (screen.Running.Count < done)
            {
                JobHands.PlayTo(screen, done);
                screen.Step(SettleSeconds);
            }
            Vector2[] move = JobHands.Move(screen);
            screen.Grab(move[0]);
            for (int i = 1; i < move.Length; i++) screen.Drag(move[i]);
        }

        // One job opened from the list, in the tall and in the short shape, and given up again; a relayout puts the held thing back, so it is taken up after it.
        static void CaptureJob(string directory, string tall, string shortOne, string job, int done, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            home.Jobs.WorkButton(job).onClick.Invoke();
            foreach (int height in new[] { TallHeight, Height })
            {
                SetScreen(controller, canvas, Width, height);
                Save(directory, height == TallHeight ? tall : shortOne, Width, height, canvas, camera, home: home, afterLayout: () => HoldTheNext(home.Job, done));
            }
            home.Job.BackButton.onClick.Invoke();
        }

        static void CaptureHomeSequences(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            string sequence = Path.Combine(directory, SequenceFolder);
            HomeController home = controller.Home;
            SetScreen(controller, canvas, Width, Height);
            controller.GoHome();
            if (!ScriptedWalk.AskFirst(controller, MostFirstSeeds, Tick)) throw new InvalidOperationException("No seed lets the prisoner across the corridor ask first.");
            PrisonScript walk = PrisonScript.ToPrisoner(home.Sim, 1);
            CaptureSequence(sequence, "10-home-letter", controller, canvas, camera, () => walk.Done || home.Laundry.IsOpen,
                () => controller.HomeAdvance(walk.Next(home.Sim), Tick), home);
            if (!home.Laundry.IsOpen) throw new InvalidOperationException("The walk to the prisoner did not open his job.");

            var thumb = new JobThumb(home.Laundry);
            CaptureSequence(sequence, "11-laundry", controller, canvas, camera, () => home.Sort.Done, () => thumb.Step(Tick), home);
            home.Laundry.OkButton.onClick.Invoke();
        }

        // A day the capture moves by hand.
        sealed class CaptureDay : IDaySource
        {
            public int? Today { get; set; }
        }

        // His own save on the third gift: waiting, with no internet, and taken; home is bound back to the game's save afterwards.
        static void CaptureGift(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            var days = new CaptureDay { Today = GiftDay };
            var save = new PlayerSave(new MemoryWardrobeStore { Text = GiftSave }, controller.Save.Economy, days);
            SetScreen(controller, canvas, Width, TallHeight);
            home.Bind(save, days, Seed, controller.ListFor(save));
            home.Open();
            for (int i = 0; i < MostHomeTicks && !home.Gift.IsOpen; i++) controller.HomeAdvance(new Vec2(-GiftWalkPush, 0f), Tick);
            if (!home.Gift.IsOpen) throw new InvalidOperationException("The walk to the bed did not open the gift.");
            Pair(directory, "62-gift", "63-gift-9x16", controller, canvas, camera, home);

            days.Today = null;
            home.Gift.Follow();
            Pair(directory, "64-gift-no-internet", "65-gift-no-internet-9x16", controller, canvas, camera, home);

            days.Today = GiftDay;
            home.Gift.Follow();
            home.Gift.TakeButton.onClick.Invoke();
            Pair(directory, "66-gift-taken", "67-gift-taken-9x16", controller, canvas, camera, home);

            home.Gift.Close();
            home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));
            CaptureHelpAndLoan(directory, controller, canvas, camera);
            CaptureLevels(directory, controller, canvas, camera);
        }

        // The bubbles, the three prisoner screens and the thing in a level; on saves of their own, except where a level needs the game's.
        static void CaptureHelpAndLoan(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = BindHome(controller, canvas, FoundRadio, out _);
            Ask(home, TomRoom, LetterKind.Loan);
            Ask(home, SlickRoom, LetterKind.Loan);
            Ask(home, DocRoom, LetterKind.Job);
            Ticks(controller, SettleTicks, home: true);
            Pair(directory, "70-home-asks", "71-home-asks-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AsksMoney, out _);
            Ask(home, NicoRoom, LetterKind.Help);
            WalkUp(controller, home, NicoRoom, () => home.Help.IsOpen, "his request");
            Pair(directory, "72-help", "73-help-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AsksMoney, out _);
            Ask(home, SlickRoom, LetterKind.Loan, false);
            home.Loan.Open(SlickRoom, home.Sim.Letters.Offer(SlickRoom));
            Pair(directory, "74-lend", "75-lend-9x16", controller, canvas, camera, home);

            // His bubble outlives the money, so the screen can open on a wallet that is too thin.
            home = BindHome(controller, canvas, AsksMoney, out PlayerSave wallet);
            Ask(home, TomRoom, LetterKind.Loan);
            SpendDownTo(wallet, controller.Save.Economy.loan.Smallest);
            home.Loan.Open(TomRoom, home.Sim.Letters.Offer(TomRoom));
            Pair(directory, "76-lend-short", "77-lend-short-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, LoanToPay, out _);
            controller.HomeAdvance(Vec2.Zero, Tick);
            if (!home.Outcome.IsOpen) throw new InvalidOperationException("The paid loan did not show.");
            Pair(directory, "78-paid", "79-paid-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, LoanToLie, out _);
            controller.HomeAdvance(Vec2.Zero, Tick);
            if (!home.Outcome.IsOpen) throw new InvalidOperationException("The lied loan did not show.");
            Pair(directory, "80-lied", "81-lied-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, FoundRadio, out _);
            WalkUp(controller, home, NicoRoom, () => home.Outcome.IsOpen, "the thanks");
            Pair(directory, "82-thanks", "83-thanks-9x16", controller, canvas, camera, home);

            foreach (ThingDef thing in ThingCatalogue.All) CaptureThing(directory, controller, canvas, camera, thing.Id);

            SetScreen(controller, canvas, Width, TallHeight);
            controller.Escaped.Show(FiveRewards(), Strings.Get(Strings.Key.EscapedThing, ThingCatalogue.Name(ThingCatalogue.All[0].Id), Roster.Name(NicoRoom)));
            Save(directory, "85-escaped-thing", Width, TallHeight, canvas, camera, null, null, controller.Escaped);
            SetScreen(controller, canvas, Width, Height);
            Save(directory, "86-escaped-thing-9x16", Width, Height, canvas, camera, null, null, controller.Escaped);
            controller.Escaped.Hide();

            controller.Home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));
        }

        // The list as a new player, with a thing hidden, lacking an item, too poor for it and with everything; then every level at its start with its hint.
        static void CaptureLevels(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            CaptureList(directory, "87-levels-new", controller, canvas, camera, "1|money=cash:0|gift=day:1,next:2");
            CaptureList(directory, "89-levels-thing", controller, canvas, camera,
                "1|money=cash:95,bottle:2|levels=level01.unseen.hearts.fast,level02.hearts,level03|gift=day:1,next:2|help=who:nico,what:radio,where:level03,pay:40,found:0");
            CaptureList(directory, "91-levels-poor", controller, canvas, camera, "1|money=cash:20|levels=level01,level02,level03|gift=day:1,next:2");
            CaptureList(directory, "93-levels-ready", controller, canvas, camera, "1|money=cash:95,bottle:1,jammer:1|levels=level01,level02,level03|gift=day:1,next:2");
            controller.Home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));

            NeedDef[] needs = LevelBuilder.All()[LastLevel].needs;
            controller.Save.Earn("capture", controller.Save.MissingPrice(needs));
            controller.Save.BuyMissing(needs);
            for (int i = 0; i <= LastLevel; i++)
            {
                foreach (int height in new[] { TallHeight, Height })
                {
                    SetScreen(controller, canvas, Width, height);
                    controller.Choose(i);
                    controller.StartAttempt(Seed);
                    Ticks(controller, SettleTicks);
                    Save(directory, 95 + 2 * i + (height == Height ? 1 : 0) + "-level-" + (i + 1) + (height == Height ? "-9x16" : ""), Width, height, canvas, camera);
                }
            }
            controller.Choose(0);
        }

        static void CaptureList(string directory, string name, GameController controller, Canvas canvas, Camera camera, string saved)
        {
            HomeController home = BindHome(controller, canvas, saved, out _);
            home.OpenLevels();
            if (!home.Levels.IsOpen) throw new InvalidOperationException("The level list did not open for " + name + ".");
            int number = int.Parse(name.Substring(0, 2), System.Globalization.CultureInfo.InvariantCulture);
            Pair(directory, name, number + 1 + name.Substring(2) + "-9x16", controller, canvas, camera, home);
        }

        // Home on a save of its own; the game's save is left as it was.
        static HomeController BindHome(GameController controller, Canvas canvas, string saved, out PlayerSave save)
        {
            var days = new CaptureDay { Today = GiftTakenDay };
            save = new PlayerSave(new MemoryWardrobeStore { Text = saved }, controller.Save.Economy, days);
            SetScreen(controller, canvas, Width, TallHeight);
            HomeController home = controller.Home;
            home.Bind(save, days, Seed, controller.ListFor(save));
            home.Open();
            return home;
        }

        static void Ask(HomeController home, int room, LetterKind kind, bool pays = true)
        {
            if (!home.Sim.Letters.Ask(room, kind, pays)) throw new InvalidOperationException("Room " + room + " cannot ask for " + kind + ".");
        }

        // Asks again until the prisoner wants that very thing.
        static Offer AskForThing(HomeController home, int room, string thing)
        {
            for (int i = 0; i < MostAskTries; i++)
            {
                Ask(home, room, LetterKind.Help);
                Offer offer = home.Sim.Letters.Offer(room);
                if (offer.Thing == thing) return offer;
            }
            throw new InvalidOperationException("Nobody asked for the " + thing + ".");
        }

        static void WalkUp(GameController controller, HomeController home, int room, Func<bool> opened, string what)
        {
            PrisonScript walk = PrisonScript.ToPrisoner(home.Sim, room);
            for (int i = 0; i < MostHomeTicks && !opened(); i++) controller.HomeAdvance(walk.Next(home.Sim), Tick);
            if (!opened()) throw new InvalidOperationException("The walk to the prisoner did not open " + what + ".");
        }

        // Buys what the kit sells until the wallet is below the amount.
        static void SpendDownTo(PlayerSave save, int below)
        {
            foreach (KitItemDef def in KitCatalogue.All)
                while (save.Money >= below && save.Buy(def.Item)) { }
            if (save.Money >= below) throw new InvalidOperationException("The wallet could not be emptied below " + below + ".");
        }

        // The level that hides his thing, with the player two cells from it and the hint on screen; on the game's own save.
        static void CaptureThing(string directory, GameController controller, Canvas canvas, Camera camera, string id)
        {
            controller.Home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));
            controller.Home.Open();
            Offer offer = AskForThing(controller.Home, NicoRoom, id);
            if (!controller.Save.TakeRequest(NicoRoom, offer)) throw new InvalidOperationException("The request was not taken.");
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            if (!controller.Level.Thing.HasValue) throw new InvalidOperationException("The level has no place for the " + id + ".");
            Cell thing = controller.Level.Thing.Value;
            var path = new List<Cell>();
            if (!GridPath.Find(controller.Level.Map, controller.Level.Map.Start, thing, path, new GridPath.Scratch(controller.Level.Map)))
                throw new InvalidOperationException("The " + id + " cannot be reached.");
            Cell near = path[Math.Max(0, path.Count - 1 - ThingStandOff)];
            if (!ScriptedWalk.WalkTo(controller, near, MaxCatchUpTicks, Tick)) throw new InvalidOperationException("The walk to the " + id + " did not arrive.");
            controller.KitHud.Teach(Strings.Get(Strings.Key.HintThing, Roster.Name(NicoRoom), ThingCatalogue.Name(id)));
            Ticks(controller, SettleTicks);
            Save(directory, "84-thing-" + id, Width, Height, canvas, camera);

            // Ends the request, so the next thing can be asked for.
            controller.Save.Win(HomeLevelId, 0, new string[0], true);
            controller.Save.GiveThing();
        }

        // Runs the script until it is done, as the capture's own thumb.
        static void Walk(GameController controller, PrisonScript script, string where)
        {
            PrisonSim sim = controller.Home.Sim;
            for (int i = 0; i < MostHomeTicks && !script.Done; i++) controller.HomeAdvance(script.Next(sim), Tick);
            if (!script.Done || sim.State != PrisonState.Walking) throw new InvalidOperationException("The walk to " + where + " did not end on its feet.");
            Ticks(controller, SettleTicks, home: true);
        }

        // The same screen in the tall and in the short shape, the second picture named for it.
        static void Pair(string directory, string tall, string shortOne, GameController controller, Canvas canvas, Camera camera, HomeController home)
        {
            SetScreen(controller, canvas, Width, TallHeight);
            controller.LayHome();
            Save(directory, tall, Width, TallHeight, canvas, camera, home: home);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            Save(directory, shortOne, Width, Height, canvas, camera, home: home);
        }

        static Look Dressed(params string[] ids)
        {
            Look look = Look.Default;
            foreach (string id in ids)
            {
                if (!Catalogue.TryGet(id, out ItemDef item)) throw new InvalidOperationException("The catalogue has no " + id + ".");
                look = look.With(item);
            }
            return look;
        }

        // The shop opened on a fresh model that saves nowhere, then the picks of the concept.
        static ShopModel OpenShop(GameController controller, string saved, IPurchaseService purchases = null, ShopTab tab = null)
        {
            var model = new ShopModel(new PlayerSave(new MemoryWardrobeStore { Text = saved }, controller.Save.Economy), purchases ?? new EditorPurchaseService());
            controller.Shop.Bind(model);
            controller.Shop.Open(tab);
            return model;
        }

        static void CaptureShop(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            ShopScreen shop = controller.Shop;

            ShopModel model = OpenShop(controller, null);
            model.Tap("skin_tone_4");
            Save(directory, "20-shop-skin", Width, TallHeight, canvas, camera, shop);

            model = OpenShop(controller, null);
            model.SelectTab(ItemSlot.Outfit);
            model.Tap("outfit_ninja");
            Save(directory, "21-shop-clothes", Width, TallHeight, canvas, camera, shop);

            model = OpenShop(controller, null);
            model.Tap("skin_tone_5");
            model.Tap("outfit_guard");
            model.Tap("cap_red");
            Save(directory, "22-shop-caps", Width, TallHeight, canvas, camera, shop);

            model = OpenShop(controller, null);
            model.Tap("skin_tone_2");
            model.Tap("extra_gold_chain");
            Save(directory, "23-shop-extras", Width, TallHeight, canvas, camera, shop);

            // The chain is bought through the fake store, so the message and the button are the real ones.
            model = OpenShop(controller, BoughtSave);
            model.SelectTab(ItemSlot.Extra);
            model.Tap("extra_gold_chain");
            model.Press();
            Save(directory, "24-shop-bought", Width, TallHeight, canvas, camera, shop);
            Save(directory, "25-shop-9x16", Width, Height, canvas, camera, shop);

            // The money tab with the medium pack chosen, then bought through the fake store, then in a build without a store.
            model = OpenShop(controller, MoneySave, null, ShopTab.Money);
            model.TapPack("money_medium");
            Save(directory, "103-shop-money", Width, TallHeight, canvas, camera, shop);
            Save(directory, "104-shop-money-9x16", Width, Height, canvas, camera, shop);
            model.Press();
            Save(directory, "105-shop-money-bought", Width, TallHeight, canvas, camera, shop);
            Save(directory, "106-shop-money-bought-9x16", Width, Height, canvas, camera, shop);
            OpenShop(controller, MoneySave, new NullPurchaseService(), ShopTab.Money);
            Save(directory, "107-shop-money-no-store", Width, TallHeight, canvas, camera, shop);
            Save(directory, "108-shop-money-no-store-9x16", Width, Height, canvas, camera, shop);

            shop.Close();
        }

        // The kit screen, then the aim, the crash and a frozen guard in a level; the items are bought from the capture's own save.
        static void CaptureKit(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            KitScreen screen = controller.KitScreen;
            var model = new KitModel(new PlayerSave(new MemoryWardrobeStore { Text = KitSave }, controller.Save.Economy));
            screen.Bind(model);
            screen.Open();
            Save(directory, "35-kit", Width, TallHeight, canvas, camera, null, screen);
            model.Tap(KitItem.Smoke);
            Save(directory, "36-kit-9x16", Width, Height, canvas, camera, null, screen);
            screen.Close();

            controller.Save.Earn("capture", CaptureMoney);
            controller.Save.Buy(KitItem.Bottle);
            controller.Save.Buy(KitItem.Shock);
            SetScreen(controller, canvas, Width, TallHeight);
            controller.StartAttempt(Seed);
            Walk(controller, Width, TallHeight);
            Vector2 at = controller.KitHud.ButtonCentre(0);
            var button = new Vec2(at.x, at.y);
            controller.Pad.Press(CaptureFinger, button);
            controller.Pad.Drag(CaptureFinger, button + CaptureDrag);
            controller.Advance(Vec2.Zero, Tick);
            Save(directory, "37-aim", Width, TallHeight, canvas, camera);

            Vec2 aim = controller.Pad.Aim;
            controller.Pad.Cancel();
            controller.Throw(0, aim);
            Flight flight = controller.Sim.Flights[0];
            for (int i = 0; i < MaxForceTicks && flight.Landings == 0; i++) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, SettleTicks);
            Save(directory, "38-crash", Width, TallHeight, canvas, camera);

            controller.StartAttempt(Seed);
            if (!ScriptedWalk.MeetOfficer(controller, 1, MaxAimTicks, Tick)) throw new InvalidOperationException("The officer never came within reach.");
            controller.Tap(1);
            Ticks(controller, ShockTicks);
            Save(directory, "39-electroshock", Width, TallHeight, canvas, camera);
            Ticks(controller, StunTicks * 2);
            Save(directory, "40-frozen", Width, TallHeight, canvas, camera);
            if (!controller.Sim.Officers[0].Stopped) throw new InvalidOperationException("The electroshock froze nobody.");

            string sequence = Path.Combine(directory, SequenceFolder);
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            Walk(controller, Width, Height);
            controller.Throw(0, aim);
            int ticks = 0;
            CaptureSequence(sequence, "03-bottle", controller, canvas, camera, () => ++ticks > BottleSequenceTicks);
            // Both, so the electroshock is in the second place again.
            controller.Save.Buy(KitItem.Bottle);
            controller.Save.Buy(KitItem.Shock);
            controller.StartAttempt(Seed);
            if (!ScriptedWalk.MeetOfficer(controller, 1, MaxAimTicks, Tick)) throw new InvalidOperationException("The officer never came within reach.");
            controller.Tap(1);
            CaptureSequence(sequence, "04-electroshock", controller, canvas, camera, () => !controller.Sim.Officers[0].Stopped);
        }

        // The knife, the gun, the smoke and the jammer: a picture and a sequence of each.
        static void CaptureItems(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            string sequence = Path.Combine(directory, SequenceFolder);
            var tapped = new (KitItem Item, string Picture, string Sequence)[] { (KitItem.Knife, "41-knife", "05-knife"), (KitItem.Gun, "42-gun", "06-gun") };
            foreach (var (item, picture, prefix) in tapped)
            {
                StartWith(controller, item);
                if (!ScriptedWalk.CatchUp(controller, 0, MaxCatchUpTicks, Tick)) throw new InvalidOperationException("The guard was not reached with the " + item + ".");
                controller.Tap(0);
                Ticks(controller, item == KitItem.Gun ? TracerTicks : PoseTicks);
                Save(directory, picture, Width, Height, canvas, camera);
                if (!controller.Sim.Officers[0].Stopped) throw new InvalidOperationException("The " + item + " stopped nobody.");

                StartWith(controller, item);
                ScriptedWalk.CatchUp(controller, 0, MaxCatchUpTicks, Tick);
                controller.Tap(0);
                int tick = 0;
                CaptureSequence(sequence, prefix, controller, canvas, camera, () => ++tick > ItemSequenceTicks);
            }
            Ticks(controller, StunTicks);
            Save(directory, "43-guard-down", Width, Height, canvas, camera);

            StartWith(controller, KitItem.Smoke);
            AimQuietly(controller);
            ThrowBetween(controller);
            Flight can = controller.Sim.Flights[0];
            for (int i = 0; i < MaxForceTicks && can.Landings == 0; i++) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, SettleTicks);
            Save(directory, "44-smoke", Width, Height, canvas, camera);
            StartWith(controller, KitItem.Smoke);
            AimQuietly(controller);
            ThrowBetween(controller);
            int smoked = 0;
            CaptureSequence(sequence, "07-smoke", controller, canvas, camera, () => ++smoked > ItemSequenceTicks);

            StartWith(controller, KitItem.Jammer);
            Walk(controller, Width, Height);
            controller.Tap(0);
            Ticks(controller, PoseTicks);
            Save(directory, "45-jammer", Width, Height, canvas, camera);
            if (!controller.Sim.Jammed) throw new InvalidOperationException("The jammer switched nothing off.");
            int jammed = 0;
            CaptureSequence(sequence, "08-jammer", controller, canvas, camera, () => ++jammed > ItemSequenceTicks);
        }

        // A guard robbed in a level, then the end screen with every reward, and with none.
        static void CaptureLoot(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            if (!ScriptedWalk.Rob(controller, MaxCatchUpTicks, Tick)) throw new InvalidOperationException("Nobody was robbed on the way to the guard.");
            Ticks(controller, StealTicks);
            Save(directory, "46-steal", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            ScriptedWalk.Rob(controller, MaxCatchUpTicks, Tick);
            int ticks = 0;
            CaptureSequence(Path.Combine(directory, SequenceFolder), "09-steal", controller, canvas, camera, () => ++ticks > StealSequenceTicks);

            EscapedScreen escaped = controller.Escaped;
            SetScreen(controller, canvas, Width, TallHeight);
            escaped.Show(FiveRewards());
            Save(directory, "47-rewards", Width, TallHeight, canvas, camera, null, null, escaped);
            SetScreen(controller, canvas, Width, Height);
            Save(directory, "48-rewards-9x16", Width, Height, canvas, camera, null, null, escaped);
            escaped.Show(new LevelReward(new RewardLine[0]));
            Save(directory, "49-rewards-none", Width, Height, canvas, camera, null, null, escaped);
            escaped.Hide();
        }

        // The concept's win: all five rows.
        static LevelReward FiveRewards() => new LevelReward(new[]
        {
            new RewardLine(RewardKind.Unseen, CaptureUnseen), new RewardLine(RewardKind.Hearts, CaptureHearts, 3f), new RewardLine(RewardKind.Fast, CaptureFast, CaptureFastSeconds),
            new RewardLine(RewardKind.Envelope, CaptureEnvelope), new RewardLine(RewardKind.Stolen, CaptureStolen, 1f),
        });

        // One item alone in the pockets, so it is always in slot 0.
        static void StartWith(GameController controller, KitItem item)
        {
            foreach (KitItemDef def in KitCatalogue.All) controller.Save.Leave(def.Item);
            controller.Save.Buy(item);
            controller.Save.Take(item);
            controller.StartAttempt(Seed);
        }

        static void ThrowBetween(GameController controller)
        {
            Vec2 toGuard = controller.Sim.Officers[0].Pose.Position - controller.Sim.PlayerPosition;
            controller.Throw(0, toGuard * (SmokeThrowShare / controller.Save.Economy.smoke.throwCells));
        }

        // He wears everything, walking to each of the four views, then shocked, lying down and behind the panel.
        static void CaptureWorn(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            var actors = Object.FindAnyObjectByType<ActorLayer>();
            actors.Wear(Dressed(DressedIds));
            SetScreen(controller, canvas, Width, Height);

            string[] names = { "26-worn-front", "27-worn-left", "28-worn-right", "29-worn-back" };
            Vec2[] headings = { new Vec2(0f, -1f), new Vec2(-1f, 0f), new Vec2(1f, 0f), new Vec2(0f, 1f) };
            for (int i = 0; i < names.Length; i++)
            {
                FaceByWalking(controller, headings[i]);
                SaveWithZoom(directory, names[i], actors, canvas, camera);
            }

            controller.StartAttempt(Seed);
            Shoot(controller);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, ShockTicks);
            SaveWithZoom(directory, "30-worn-shock", actors, canvas, camera);

            controller.StartAttempt(Seed, 1);
            Shoot(controller);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, TracerTicks + FallTicks);
            SaveWithZoom(directory, "31-worn-down", actors, canvas, camera);

            for (int i = 0; i < MaxPanelTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            if (!controller.Hud.CaughtPanel.activeSelf) throw new InvalidOperationException("The shot panel never showed.");
            Save(directory, "34-panel-shop", Width, Height, canvas, camera);

            actors.Wear(Look.Default);
        }

        // Pushes the stick along one heading until he has really moved, since only a walk turns him to a side; at a wall he first backs away, then the next seed.
        static void FaceByWalking(GameController controller, Vec2 heading)
        {
            MoveConfig move = new StealthConfig().move;
            float push = (move.walkFrom + move.runFrom) / 2f;
            for (ulong seed = Seed; seed < Seed + MaxFacingSeeds; seed++)
            {
                foreach (float backAway in BackAway)
                {
                    controller.StartAttempt(seed);
                    for (int i = 0; i < FacingTicks && backAway != 0f; i++) controller.Advance(heading * (-push), Tick);
                    Vec2 start = controller.Sim.PlayerPosition;
                    for (int i = 0; i < FacingTicks; i++) controller.Advance(heading * push, Tick);
                    if (controller.Sim.Outcome == Outcome.Playing && Vec2.Distance(start, controller.Sim.PlayerPosition) >= FacingMinMoved) return;
                }
            }
            throw new InvalidOperationException("No seed lets him walk toward " + heading + ".");
        }

        static void SaveWithZoom(string directory, string name, ActorLayer actors, Canvas canvas, Camera camera)
        {
            Save(directory, name, Width, Height, canvas, camera);

            // The camera moves in close, so the crop has the picture's own pixels and is not a resize.
            Vector3 feet = actors.transform.Find("Player").position;
            Vector3 position = camera.transform.position;
            float size = camera.orthographicSize;
            camera.transform.position = new Vector3(feet.x, feet.y + ZoomRise, position.z);
            camera.orthographicSize = ZoomHalfHeight;
            canvas.gameObject.SetActive(false);
            try
            {
                Save(directory, name + ZoomSuffix, ZoomPixels, ZoomPixels, canvas, camera);
            }
            finally
            {
                canvas.gameObject.SetActive(true);
                camera.transform.position = position;
                camera.orthographicSize = size;
            }
        }

        // Two lives lost to the taser's shock and the last one to the gun, frame by frame and as a sequence for the preview GIF.
        static void CaptureLives(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            controller.StartAttempt(Seed);
            Shoot(controller);
            Save(directory, "14-taser-aiming", Width, Height, canvas, camera);
            StealthSim shocked = controller.Sim;
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, ShockTicks);
            Save(directory, "15-shock", Width, Height, canvas, camera);
            Ticks(controller, StunTicks);
            Save(directory, "16-stun", Width, Height, canvas, camera);
            for (int i = 0; i < MaxStunTicks && controller.Sim == shocked; i++) controller.Advance(Vec2.Zero, Tick);
            if (controller.Sim == shocked) throw new InvalidOperationException("The stun never ended.");
            controller.Advance(Vec2.Zero, Tick);
            Save(directory, "17-life-lost", Width, Height, canvas, camera);

            controller.StartAttempt(Seed, 1);
            Shoot(controller);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, BleedTicks);
            Save(directory, "18-bleeding", Width, Height, canvas, camera);
            for (int i = 0; i < MaxPanelTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            if (!controller.Hud.CaughtPanel.activeSelf) throw new InvalidOperationException("The shot panel never showed.");
            Save(directory, "19-shot-panel", Width, Height, canvas, camera);

            string sequence = Path.Combine(directory, SequenceFolder);
            if (Directory.Exists(sequence))
                foreach (string old in Directory.GetFiles(sequence, "*.png")) File.Delete(old);
            Directory.CreateDirectory(sequence);

            controller.StartAttempt(Seed);
            AimQuietly(controller);
            StealthSim lifeOne = controller.Sim;
            CaptureSequence(sequence, "01-shock", controller, canvas, camera, () => controller.Sim != lifeOne);

            controller.StartAttempt(Seed, 1);
            AimQuietly(controller);
            CaptureSequence(sequence, "02-last-shot", controller, canvas, camera, () => controller.Hud.CaughtPanel.activeSelf);
        }

        // Saves every few ticks until the end condition holds, and for a short while after it.
        static void CaptureSequence(string directory, string prefix, GameController controller, Canvas canvas, Camera camera, Func<bool> ended,
            Action step = null, HomeController home = null)
        {
            if (step == null) step = () => controller.Advance(Vec2.Zero, Tick);
            int endedAt = -1;
            int saved = 0;
            for (int tick = 0; tick < MaxSequenceTicks; tick++)
            {
                if (tick % SequenceEvery == 0) Save(directory, prefix + "-" + (saved++).ToString("D3"), Width, Height, canvas, camera, home: home);
                if (endedAt < 0 && ended()) endedAt = tick;
                if (endedAt >= 0 && tick - endedAt >= SequenceTailTicks) return;
                step();
            }
            throw new InvalidOperationException("The sequence " + prefix + " never ended.");
        }

        static void Ticks(GameController controller, int count, bool home = false)
        {
            for (int i = 0; i < count; i++)
            {
                if (home) controller.HomeAdvance(Vec2.Zero, Tick);
                else controller.Advance(Vec2.Zero, Tick);
            }
        }

        // Like Shoot, but stops the moment the gun is up, so the sequence catches the whole aim.
        static void AimQuietly(GameController controller)
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxAimTicks && !officer.Aiming; i++) controller.Advance(Vec2.Zero, Tick);
            if (!officer.Aiming) throw new InvalidOperationException("The officer never aimed.");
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

            string[] names = { "10-sheet-prisoner", "11-sheet-officer", "12-sheet-camera", "32-sheet-dressed", "33-sheet-ninja" };
            AnimationSheet.Who[] who = { AnimationSheet.Who.Prisoner, AnimationSheet.Who.Officer, AnimationSheet.Who.Camera, AnimationSheet.Who.Prisoner, AnimationSheet.Who.Prisoner };
            Look[] looks = { Look.Default, Look.Default, Look.Default, Dressed(DressedIds), Dressed(NinjaIds) };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject sheet = AnimationSheet.Build(who[i], art, config.view, disc, square, material, camera, looks[i]);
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

        // Mirrors the scaler's match-both-axes rule at the reference size, since the scaler cannot run here.
        static void SetScale(Canvas canvas, int width, int height) =>
            canvas.scaleFactor = Mathf.Pow(2f, 0.5f * (Mathf.Log(width / 1080f, 2f) + Mathf.Log(height / 1920f, 2f)));

        // The item buttons are laid out in the frame before the picture, so the scale has to be right by then.
        static void SetScreen(GameController controller, Canvas canvas, int width, int height)
        {
            SetScale(canvas, width, height);
            controller.UseFixedScreen(width, height);
        }

        static void Save(string directory, string name, int width, int height, Canvas canvas, Camera camera, ShopScreen shop = null, KitScreen kit = null, EscapedScreen escaped = null,
            HomeController home = null, Action afterLayout = null)
        {
            SetScale(canvas, width, height);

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
                // The shop lays itself out in Update, which edit mode never runs.
                if (shop != null && shop.IsOpen) shop.Relayout();
                if (kit != null && kit.IsOpen) kit.Relayout();
                if (escaped != null && escaped.IsOpen) escaped.Relayout();
                if (home != null && home.IsOpen) home.Relayout();
                afterLayout?.Invoke();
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
