using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Owns the prison home, its three screens and the job in progress; the game controller only switches between home and a level.
    public sealed class HomeController : MonoBehaviour
    {
        [SerializeField] HiddenConfig config;
        [SerializeField] PrisonView prisonView;
        [SerializeField] HomeScreen screen;
        [SerializeField] JobsScreen jobs;
        [SerializeField] LaundryScreen laundry;

        PlayerSave save;
        Rng seeds;
        Look look = Look.Default;
        bool open;
        bool boundOnce;
        // The job runs for a prisoner who asked, or from the list, which then waits and comes back.
        bool fromPrisoner;
        bool listWaits;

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
        public bool Blocked => jobs.IsOpen || laundry.IsOpen;
        // Set by the game: true while a screen of its own, such as the shop, lies over the prison.
        public Func<bool> Covered { get; set; }

        bool Free => CanLeave && !(Covered != null && Covered());

        public bool CanLeave => open && Sim.State == PrisonState.Walking && !Blocked;

        public void Bind(PlayerSave playerSave, IDaySource days, ulong seed, int level)
        {
            Close();
            if (boundOnce) Unhook();
            boundOnce = true;
            save = playerSave;
            seeds = new Rng(seed);
            Sim = null;
            Sort = null;
            fromPrisoner = listWaits = false;
            screen.Bind(level);
            jobs.Bind(save, days);
            laundry.Bind();
            screen.Wear(look);
            screen.ShowMoney(save.Money);
            Hook();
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
        }

        // Stays on through a rebuild and shows on the player already standing there.
        public void Wear(Look worn)
        {
            look = worn;
            prisonView.Wear(look);
            screen.Wear(look);
        }

        public void ShowMoney(int amount) => screen.ShowMoney(amount);

        // The first time builds the prison; after that he is back in his own cell with the requests kept.
        public void Open()
        {
            prisonView.gameObject.SetActive(true);
            if (Sim == null)
            {
                Sim = new PrisonSim(config.prison, config.stealth, seeds.NextULong());
                prisonView.Wear(look);
                prisonView.Bind(Sim);
            }
            else Sim.ReturnHome();
            open = true;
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
            screen.HideSeen();
            screen.Hide();
            prisonView.gameObject.SetActive(false);
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (!open) return;
            PrisonState before = Sim.State;
            Sim.Tick(stick, dt);
            prisonView.Refresh(Sim, dt);
            screen.MoveYou(Sim.PlayerPosition);
            if (before == Sim.State) return;
            if (Sim.State == PrisonState.Seen) screen.ShowSeen(Sim.LostRoom >= 0);
            else if (Sim.State == PrisonState.AtPrisoner) StartLaundry(true);
        }

        public void Relayout()
        {
            screen.Relayout();
            if (jobs.IsOpen) jobs.Relayout();
            if (laundry.IsOpen) laundry.Refit();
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
            save.FinishJob(JobCatalogue.Laundry);
            if (fromPrisoner) Sim.EndJob(true);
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
