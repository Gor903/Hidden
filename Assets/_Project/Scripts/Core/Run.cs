using System;

namespace Hidden.Core
{
    // Lives, the weapon and the stun around the sims; each life is a fresh sim of the same level, which stays solvable because enemies are functions of time.
    public sealed class Run
    {
        readonly StealthConfig config;
        readonly LevelPay pay;
        float pauseLeft;

        public GeneratedLevel Level { get; }
        public Kit Kit { get; }
        public StealthSim Sim { get; private set; }
        public int Lives { get; private set; }
        // Fixed per life, so a stun keeps the taser out.
        public Weapon Weapon { get; private set; }
        public bool Over { get; private set; }
        public Loot Loot { get; }
        // Playing time over all lives, without the pauses between them.
        public float PlayedSeconds { get; private set; }
        // Anyone showed a "?" or a "!" in any life; where a bottle must be thrown, its noise alone does not count.
        public bool Noticed { get; private set; }
        // Null until the run is won, and for good in one that pays nothing.
        public LevelReward Reward { get; private set; }

        public Run(GeneratedLevel level, StealthConfig config, int lives, Kit kit = null, LevelPay pay = null)
        {
            Level = level;
            Kit = kit ?? new Kit();
            this.config = config;
            this.pay = pay;
            Loot = new Loot(level, pay);
            Lives = Math.Max(0, lives);
            Over = Lives == 0;
            StartLife();
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (Over) return;
            if (Sim.Outcome == Outcome.Playing)
            {
                Sim.Tick(stick, dt);
                PlayedSeconds += dt;
                Noticed |= Level.Plan != null ? Sim.Seen : Sim.Noticed;
                Loot.Take(Sim);
                if (Sim.Outcome != Outcome.Playing) EndLife();
                return;
            }
            pauseLeft -= dt;
            if (pauseLeft <= 0f) StartLife();
        }

        // Where the thrown item in that slot would land.
        public Vec2 ThrowLanding(int slot, Vec2 aim) =>
            Sim.ThrowLanding(aim, Kit.ItemIn(slot) == KitItem.Smoke ? Kit.Economy.smoke.throwCells : Kit.Economy.bottle.throwCells);

        // The item is spent only when the sim took the action.
        public bool Throw(int slot, Vec2 aim)
        {
            if (Kit.Left(slot) <= 0) return false;
            switch (Kit.ItemIn(slot))
            {
                case KitItem.Bottle: return Sim.ThrowBottle(aim, Kit.Economy.bottle) && Kit.Use(slot);
                case KitItem.Smoke: return Sim.ThrowSmoke(aim, Kit.Economy.smoke) && Kit.Use(slot);
                default: return false;
            }
        }

        // The guard a tap on that slot would reach, or -1.
        public int Target(int slot)
        {
            if (Kit.Left(slot) <= 0) return -1;
            switch (Kit.ItemIn(slot))
            {
                case KitItem.Shock: return Sim.ShockTarget(Kit.Economy.shock);
                case KitItem.Knife: return Sim.KnifeTarget(Kit.Economy.knife);
                case KitItem.Gun: return Sim.GunTarget(Kit.Economy.gun);
                default: return -1;
            }
        }

        // Whether a tap on that slot would do anything now.
        public bool CanTap(int slot) => Kit.Has(slot, KitItem.Jammer) ? Sim.CanJam : Target(slot) >= 0;

        // True when the item worked and was spent; the guard is the one it reached, or -1 for the jammer.
        public bool Tap(int slot, out int guard)
        {
            guard = -1;
            if (Kit.Left(slot) <= 0) return false;
            switch (Kit.ItemIn(slot))
            {
                case KitItem.Jammer: return Sim.Jam(Kit.Economy.jammer) && Kit.Use(slot);
                case KitItem.Shock: guard = Sim.Shock(Kit.Economy.shock); break;
                case KitItem.Knife: guard = Sim.Knife(Kit.Economy.knife); break;
                case KitItem.Gun: guard = Sim.Shoot(Kit.Economy.gun); break;
            }
            return guard >= 0 && Kit.Use(slot);
        }

        void StartLife()
        {
            StealthSim earlier = Sim;
            Kit.NewLife();
            Sim = new StealthSim(Level, config);
            if (earlier != null) Sim.KeepDown(earlier);
            Weapon = Lives > 1 ? Weapon.Taser : Weapon.Gun;
        }

        void EndLife()
        {
            if (Sim.Outcome == Outcome.Won)
            {
                Over = true;
                Reward = pay?.Collect(this);
                return;
            }
            bool shot = Sim.Outcome == Outcome.Shot;
            Lives = shot || config.lives.touchCostsLife ? Lives - 1 : 0;
            Over = Lives <= 0;
            pauseLeft = shot ? config.lives.shockStunSeconds : config.lives.caughtPauseSeconds;
        }
    }
}
