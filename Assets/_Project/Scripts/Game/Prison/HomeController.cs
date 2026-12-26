using System;
using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Owns the prison home, its screens and the job in progress; the game controller only switches between home and a level.
    public sealed class HomeController : MonoBehaviour
    {
        static readonly string[] NoLevels = new string[0];

        [SerializeField] HiddenConfig config;
        [SerializeField] PrisonView prisonView;
        [SerializeField] HomeScreen screen;
        [SerializeField] LevelsScreen levels;
        [SerializeField] JobsScreen jobs;
        // One for every job that is ready.
        [SerializeField] JobScreen[] jobScreens;
        [SerializeField] GiftScreen gift;
        [SerializeField] HelpScreen help;
        [SerializeField] LoanScreen loan;
        [SerializeField] OutcomeScreen outcome;

        PlayerSave save;
        Rng seeds;
        Look look = Look.Default;
        bool open;
        bool boundOnce;
        LevelList list;
        // The jobs were opened from the level list, which waits under them.
        bool levelsWait;
        // The job runs for a prisoner who asked, or from the list, which then waits and comes back.
        bool fromPrisoner;
        bool listWaits;
        // The job in progress, or null.
        JobScreen job;
        // How long home has gone without a known day, which the bed waits out before it says there is no internet.
        float unknownFor;

        // The place in the list of the level he starts, from 0.
        public event Action<int> LevelRequested;
        public event Action KitRequested;
        public event Action ShopRequested;
        public event Action MoneyRequested;

        public bool IsOpen => open;
        public PrisonSim Sim { get; private set; }
        // The last job started.
        public JobTask Task { get; private set; }
        public LaundrySort Sort => Task as LaundrySort;
        public Look Look => look;
        public PrisonView View => prisonView;
        public HomeScreen Screen => screen;
        public LevelsScreen Levels => levels;
        public JobsScreen Jobs => jobs;
        public LaundryScreen Laundry => (LaundryScreen)JobScreenOf(JobCatalogue.Laundry);
        // The screen of the job in progress, or null.
        public JobScreen Job => job;
        public GiftScreen Gift => gift;
        public HelpScreen Help => help;
        public LoanScreen Loan => loan;
        public OutcomeScreen Outcome => outcome;
        public bool Blocked => levels.IsOpen || jobs.IsOpen || job != null || gift.IsOpen || help.IsOpen || loan.IsOpen || outcome.IsOpen;
        // Set by the game: true while a screen of its own, such as the shop, lies over the prison.
        public Func<bool> Covered { get; set; }
        // Set by the game: true while money is on sale, which is when the level list may lead to the shop.
        public Func<bool> MoneyOnSale
        {
            get => levels.MoneyOnSale;
            set => levels.MoneyOnSale = value;
        }

        bool Free => CanLeave && !(Covered != null && Covered());

        public bool CanLeave => open && Sim.State == PrisonState.Walking && !Blocked;

        public JobScreen JobScreenOf(string id)
        {
            foreach (JobScreen one in jobScreens)
                if (one.Job == id) return one;
            throw new ArgumentOutOfRangeException(nameof(id), id, "No screen for this job.");
        }

        // Without a list there is no level to choose and nobody asks for a thing from one.
        public void Bind(PlayerSave playerSave, IDaySource days, ulong seed, LevelList levelList = null)
        {
            Close();
            if (boundOnce) Unhook();
            boundOnce = true;
            save = playerSave;
            list = levelList;
            save.KeepHelpIn(ThingLevelIds);
            seeds = new Rng(seed);
            Sim = null;
            Task = null;
            job = null;
            fromPrisoner = listWaits = levelsWait = false;
            unknownFor = 0f;
            screen.Bind();
            levels.Bind(save, list);
            jobs.Bind(save, days);
            foreach (JobScreen one in jobScreens) one.Bind();
            gift.Bind(save);
            gift.Wear(look);
            help.Bind(save);
            loan.Bind(save);
            outcome.Bind(save);
            screen.Wear(look);
            screen.ShowMoney(save.Money);
            Hook();
            ShowAsks();
        }

        void Hook()
        {
            screen.EscapeRequested += OpenLevels;
            levels.PlayRequested += AskToPlay;
            levels.EarnRequested += EarnMoney;
            levels.MoneyRequested += BuyMoney;
            jobs.Closed += BackToLevels;
            screen.KitRequested += AskForKit;
            screen.ShopRequested += AskForShop;
            screen.JobsRequested += OpenJobs;
            screen.SeenRead += Continue;
            jobs.WorkRequested += Work;
            foreach (JobScreen one in jobScreens)
            {
                one.Finished += Finish;
                one.Again += TryAgain;
                one.Left += Leave;
            }
            gift.Closed += GiftClosed;
            help.Taken += TakeRequest;
            help.Left += LeaveOffer;
            loan.Lent += Lend;
            loan.Refused += Refuse;
            loan.Left += LeaveOffer;
            outcome.Left += LeaveOutcome;
        }

        void Unhook()
        {
            screen.EscapeRequested -= OpenLevels;
            levels.PlayRequested -= AskToPlay;
            levels.EarnRequested -= EarnMoney;
            levels.MoneyRequested -= BuyMoney;
            jobs.Closed -= BackToLevels;
            screen.KitRequested -= AskForKit;
            screen.ShopRequested -= AskForShop;
            screen.JobsRequested -= OpenJobs;
            screen.SeenRead -= Continue;
            jobs.WorkRequested -= Work;
            foreach (JobScreen one in jobScreens)
            {
                one.Finished -= Finish;
                one.Again -= TryAgain;
                one.Left -= Leave;
            }
            gift.Closed -= GiftClosed;
            help.Taken -= TakeRequest;
            help.Left -= LeaveOffer;
            loan.Lent -= Lend;
            loan.Refused -= Refuse;
            loan.Left -= LeaveOffer;
            outcome.Left -= LeaveOutcome;
        }

        // Stays on through a rebuild and shows on the player already standing there.
        public void Wear(Look worn)
        {
            look = worn;
            prisonView.Wear(look);
            screen.Wear(look);
            gift.Wear(look);
        }

        public void ShowMoney(int amount) => screen.ShowMoney(amount);

        // The first time builds the prison; after that he is back in his own cell with the requests kept.
        public void Open()
        {
            prisonView.gameObject.SetActive(true);
            if (Sim == null)
            {
                ulong prison = seeds.NextULong();
                Sim = new PrisonSim(config.prison, config.stealth, prison, new OfferMaker(save, ThingLevelIds, prison));
                prisonView.Wear(look);
                prisonView.Bind(Sim);
            }
            else Sim.ReturnHome();
            list?.Refresh();
            ShowAsks();
            open = true;
            RefreshGift(0f);
            prisonView.Refresh(Sim, 0f);
            screen.HideSeen();
            screen.Show();
            screen.MoveYou(Sim.PlayerPosition);
        }

        // Whatever was open goes with it; a job given up this way leaves its request in place.
        public void Close()
        {
            if (!open) return;
            open = false;
            if (job != null)
            {
                job.Hide();
                job = null;
                if (fromPrisoner) Sim.EndJob(false);
            }
            fromPrisoner = listWaits = levelsWait = false;
            levels.Hide();
            jobs.Hide();
            if (help.IsOpen || loan.IsOpen)
            {
                help.Hide();
                loan.Hide();
                Sim.EndJob(false);
            }
            outcome.Hide();
            if (gift.IsOpen)
            {
                gift.Hide();
                Sim.LeaveBed();
            }
            screen.HideSeen();
            screen.Hide();
            prisonView.gameObject.SetActive(false);
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (!open) return;
            if (Free && Settle()) return;
            PrisonState before = Sim.State;
            RefreshGift(dt);
            Sim.Tick(stick, dt);
            prisonView.Refresh(Sim, dt);
            screen.MoveYou(Sim.PlayerPosition);
            if (before == Sim.State) return;
            if (Sim.State == PrisonState.Seen) screen.ShowSeen(Sim.LostRoom >= 0);
            else if (Sim.State == PrisonState.AtPrisoner) Meet(Sim.JobRoom);
            else if (Sim.State == PrisonState.Bringing) Bring(Sim.JobRoom);
            else if (Sim.State == PrisonState.AtBed) gift.Open();
        }

        public void Relayout()
        {
            screen.Relayout();
            if (levels.IsOpen) levels.Relayout();
            if (jobs.IsOpen) jobs.Relayout();
            if (job != null) job.Refit();
            if (gift.IsOpen) gift.Relayout();
            if (help.IsOpen) help.Relayout();
            if (loan.IsOpen) loan.Relayout();
            if (outcome.IsOpen) outcome.Relayout();
        }

        // The envelope lies on his bed while a gift is ready, and once the day stays unknown past the grace, so the bed can ask for internet.
        void RefreshGift(float dt)
        {
            GiftState state = save.Gift;
            unknownFor = state == GiftState.NoDay ? unknownFor + dt : 0f;
            Sim.GiftWaits = state == GiftState.Ready || state == GiftState.NoDay && unknownFor >= config.prison.giftGraceSeconds;
            prisonView.ShowGift(Sim.GiftWaits);
        }

        void GiftClosed()
        {
            Sim.LeaveBed();
            RefreshGift(0f);
        }

        // A loan that is due is settled on the first free home frame, before the player can move.
        bool Settle()
        {
            LoanEnd? end = save.SettleLoan();
            if (!end.HasValue) return false;
            ShowAsks();
            outcome.ShowEnd(end.Value);
            return true;
        }

        void Meet(int room)
        {
            Offer offer = Sim.Letters.Offer(room);
            if (offer.Kind == LetterKind.Help) help.Open(room, offer, HomeHint.LevelNumber(LevelIds, offer.Level));
            else if (offer.Kind == LetterKind.Loan) loan.Open(room, offer);
            else StartJob(JobCatalogue.TryGet(offer.Job, out JobDef def) && def.Ready ? offer.Job : JobCatalogue.Laundry, true);
        }

        void Bring(int room)
        {
            string thing = save.Help.Thing;
            int pay = save.GiveThing();
            Sim.EndJob(true);
            ShowAsks();
            outcome.ShowThanks(room, thing, pay);
        }

        // The hint line and the thing in his bubble follow what was promised; they make strings, so never per frame.
        void ShowAsks()
        {
            screen.ShowHint(HomeHint.Of(save, LevelIds));
            prisonView.ShowThing(save.Help.Found ? save.Help.Thing : null);
        }

        void TakeRequest()
        {
            if (Sim.State != PrisonState.AtPrisoner) return;
            int room = Sim.JobRoom;
            Offer offer = Sim.Letters.Offer(room);
            if (!save.TakeRequest(room, offer)) return;
            help.Hide();
            Sim.Accept();
            ShowAsks();
        }

        void Lend(int amount)
        {
            if (Sim.State != PrisonState.AtPrisoner) return;
            int room = Sim.JobRoom;
            Offer offer = Sim.Letters.Offer(room);
            if (!save.Lend(room, amount, offer)) return;
            loan.Hide();
            Sim.Accept();
            ShowAsks();
        }

        void Refuse()
        {
            loan.Hide();
            Sim.EndJob(true);
        }

        void LeaveOffer()
        {
            help.Hide();
            loan.Hide();
            Sim.EndJob(false);
        }

        void StartJob(string id, bool prisoner)
        {
            fromPrisoner = prisoner;
            job = JobScreenOf(id);
            NewTask();
        }

        void NewTask()
        {
            Task = JobTasks.New(job.Job, config.prison, seeds.NextULong());
            job.Open(Task, save.JobPay(job.Job));
        }

        // Time ran out: a new one at once, with the letter and the list as they were.
        void TryAgain()
        {
            if (job != null) NewTask();
        }

        IReadOnlyList<string> LevelIds => list != null ? list.Ids : NoLevels;

        IReadOnlyList<string> ThingLevelIds => list != null ? list.ThingIds : NoLevels;

        // Also the way back from a lost level he no longer has the items for.
        public void OpenLevels()
        {
            if (Free && list != null) levels.Open();
        }

        void AskToPlay(int level)
        {
            if (levels.IsOpen && list.CanPlay(level)) LevelRequested?.Invoke(level);
        }

        void EarnMoney()
        {
            if (!levels.IsOpen) return;
            levelsWait = true;
            levels.Hide();
            jobs.Open();
        }

        // The list waits hidden while the game shows the shop, and comes back when it closes.
        void BuyMoney()
        {
            if (!levels.IsOpen) return;
            levelsWait = true;
            levels.Hide();
            MoneyRequested?.Invoke();
        }

        void LeaveOutcome()
        {
            outcome.Hide();
            BackToLevels();
        }

        // A loan that fell due meanwhile comes first, so its money can be spent in the list.
        public void BackToLevels()
        {
            if (!levelsWait || Settle()) return;
            levelsWait = false;
            levels.Open();
        }

        void AskForKit()
        {
            if (CanLeave) KitRequested?.Invoke();
        }

        void AskForShop()
        {
            if (CanLeave) ShopRequested?.Invoke();
        }

        void OpenJobs()
        {
            if (Free) jobs.Open();
        }

        void Work(string id)
        {
            if (!jobs.IsOpen || !JobCatalogue.TryGet(id, out JobDef def) || !def.Ready) return;
            listWaits = true;
            jobs.Hide();
            StartJob(id, false);
        }

        void Continue()
        {
            if (open) Sim.Continue();
        }

        // Paid on the last piece, so closing the game on the button loses nothing.
        void Finish()
        {
            job.ShowPaid(save.FinishJob(job.Job));
            if (fromPrisoner) Sim.EndJob(true);
            ShowAsks();
        }

        void Leave(bool finished)
        {
            if (fromPrisoner && !finished) Sim.EndJob(false);
            fromPrisoner = false;
            job = null;
            if (!listWaits) return;
            listWaits = false;
            jobs.Return();
        }
    }
}
