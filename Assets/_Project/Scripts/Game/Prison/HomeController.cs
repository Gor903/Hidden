using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Owns the prison home, its four screens and the job in progress; the game controller only switches between home and a level.
    public sealed class HomeController : MonoBehaviour
    {
        [SerializeField] HiddenConfig config;
        [SerializeField] PrisonView prisonView;
        [SerializeField] HomeScreen screen;
        [SerializeField] JobsScreen jobs;
        [SerializeField] LaundryScreen laundry;
        [SerializeField] GiftScreen gift;
        [SerializeField] HelpScreen help;
        [SerializeField] LoanScreen loan;
        [SerializeField] OutcomeScreen outcome;

        PlayerSave save;
        Rng seeds;
        Look look = Look.Default;
        bool open;
        bool boundOnce;
        // The levels the player can play, which a request may hide a thing in.
        string[] levels = new string[0];
        // The job runs for a prisoner who asked, or from the list, which then waits and comes back.
        bool fromPrisoner;
        bool listWaits;
        // How long home has gone without a known day, which the bed waits out before it says there is no internet.
        float unknownFor;

        public event Action EscapeRequested;
        public event Action KitRequested;
        public event Action ShopRequested;

        public bool IsOpen => open;
        public PrisonSim Sim { get; private set; }
        public LaundrySort Sort { get; private set; }
        public Look Look => look;
        public PrisonView View => prisonView;
        public HomeScreen Screen => screen;
        public JobsScreen Jobs => jobs;
        public LaundryScreen Laundry => laundry;
        public GiftScreen Gift => gift;
        public HelpScreen Help => help;
        public LoanScreen Loan => loan;
        public OutcomeScreen Outcome => outcome;
        public bool Blocked => jobs.IsOpen || laundry.IsOpen || gift.IsOpen || help.IsOpen || loan.IsOpen || outcome.IsOpen;
        // Set by the game: true while a screen of its own, such as the shop, lies over the prison.
        public Func<bool> Covered { get; set; }

        bool Free => CanLeave && !(Covered != null && Covered());

        public bool CanLeave => open && Sim.State == PrisonState.Walking && !Blocked;

        public void Bind(PlayerSave playerSave, IDaySource days, ulong seed, int level, params string[] playable)
        {
            Close();
            if (boundOnce) Unhook();
            boundOnce = true;
            save = playerSave;
            levels = playable;
            save.KeepHelpIn(levels);
            seeds = new Rng(seed);
            Sim = null;
            Sort = null;
            fromPrisoner = listWaits = false;
            unknownFor = 0f;
            screen.Bind(level);
            jobs.Bind(save, days);
            laundry.Bind();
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
            screen.EscapeRequested += AskToEscape;
            screen.KitRequested += AskForKit;
            screen.ShopRequested += AskForShop;
            screen.JobsRequested += OpenJobs;
            screen.SeenRead += Continue;
            jobs.WorkRequested += Work;
            laundry.Finished += Finish;
            laundry.Left += Leave;
            gift.Closed += GiftClosed;
            help.Taken += TakeRequest;
            help.Left += LeaveOffer;
            loan.Lent += Lend;
            loan.Refused += Refuse;
            loan.Left += LeaveOffer;
            outcome.Left += outcome.Hide;
        }

        void Unhook()
        {
            screen.EscapeRequested -= AskToEscape;
            screen.KitRequested -= AskForKit;
            screen.ShopRequested -= AskForShop;
            screen.JobsRequested -= OpenJobs;
            screen.SeenRead -= Continue;
            jobs.WorkRequested -= Work;
            laundry.Finished -= Finish;
            laundry.Left -= Leave;
            gift.Closed -= GiftClosed;
            help.Taken -= TakeRequest;
            help.Left -= LeaveOffer;
            loan.Lent -= Lend;
            loan.Refused -= Refuse;
            loan.Left -= LeaveOffer;
            outcome.Left -= outcome.Hide;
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
                Sim = new PrisonSim(config.prison, config.stealth, prison, new OfferMaker(save, levels, prison));
                prisonView.Wear(look);
                prisonView.Bind(Sim);
            }
            else Sim.ReturnHome();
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
            if (laundry.IsOpen)
            {
                laundry.Hide();
                if (fromPrisoner) Sim.EndJob(false);
            }
            fromPrisoner = listWaits = false;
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
            if (jobs.IsOpen) jobs.Relayout();
            if (laundry.IsOpen) laundry.Refit();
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
            if (offer.Kind == LetterKind.Help) help.Open(room, offer, HomeHint.LevelNumber(levels, offer.Level));
            else if (offer.Kind == LetterKind.Loan) loan.Open(room, offer);
            else StartLaundry(true);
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
            screen.ShowHint(HomeHint.Of(save, levels));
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

        void StartLaundry(bool prisoner)
        {
            fromPrisoner = prisoner;
            Sort = new LaundrySort(config.prison.laundryEach, seeds.NextULong());
            laundry.Open(Sort, save.JobPay(JobCatalogue.Laundry));
        }

        void AskToEscape()
        {
            if (Free) EscapeRequested?.Invoke();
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

        void Work(string job)
        {
            if (job != JobCatalogue.Laundry || !jobs.IsOpen) return;
            listWaits = true;
            jobs.Hide();
            StartLaundry(false);
        }

        void Continue()
        {
            if (open) Sim.Continue();
        }

        // Paid on the last piece, so closing the game on the button loses nothing.
        void Finish()
        {
            laundry.ShowPaid(save.FinishJob(JobCatalogue.Laundry));
            if (fromPrisoner) Sim.EndJob(true);
            ShowAsks();
        }

        void Leave(bool finished)
        {
            if (fromPrisoner && !finished) Sim.EndJob(false);
            fromPrisoner = false;
            if (!listWaits) return;
            listWaits = false;
            jobs.Open();
        }
    }
}
