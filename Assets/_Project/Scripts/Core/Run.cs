using System;

namespace Hidden.Core
{
    // Lives, the weapon and the stun around the sims; each life is a fresh sim of the same level, which stays solvable because enemies are functions of time.
    public sealed class Run
    {
        readonly StealthConfig config;
        float pauseLeft;

        public GeneratedLevel Level { get; }
        public Kit Kit { get; }
        public StealthSim Sim { get; private set; }
        public int Lives { get; private set; }
        // Fixed per life, so a stun keeps the taser out.
        public Weapon Weapon { get; private set; }
        public bool Over { get; private set; }

        public Run(GeneratedLevel level, StealthConfig config, int lives, Kit kit = null)
        {
            Level = level;
            Kit = kit ?? new Kit();
            this.config = config;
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
                if (Sim.Outcome != Outcome.Playing) EndLife();
                return;
            }
            pauseLeft -= dt;
            if (pauseLeft <= 0f) StartLife();
        }

        public Vec2 BottleLanding(Vec2 aim) => Sim.BottleLanding(aim, Kit.Economy.bottle);

        // The item is spent only when the sim took the action.
        public bool Throw(int slot, Vec2 aim) =>
            Kit.Has(slot, KitItem.Bottle) && Sim.ThrowBottle(aim, Kit.Economy.bottle) && Kit.Use(slot);

        // The guard within reach of the electroshock in that slot, or -1.
        public int ShockTarget(int slot) => Kit.Has(slot, KitItem.Shock) ? Sim.ShockTarget(Kit.Economy.shock) : -1;

        // The guard it froze, or -1 when nothing happened and nothing was spent.
        public int Shock(int slot)
        {
            if (!Kit.Has(slot, KitItem.Shock)) return -1;
            int target = Sim.Shock(Kit.Economy.shock);
            if (target >= 0) Kit.Use(slot);
            return target;
        }

        void StartLife()
        {
            Sim = new StealthSim(Level, config);
            Weapon = Lives > 1 ? Weapon.Taser : Weapon.Gun;
        }

        void EndLife()
        {
            if (Sim.Outcome == Outcome.Won)
            {
                Over = true;
                return;
            }
            bool shot = Sim.Outcome == Outcome.Shot;
            Lives = shot || config.lives.touchCostsLife ? Lives - 1 : 0;
            Over = Lives <= 0;
            pauseLeft = shot ? config.lives.shockStunSeconds : config.lives.caughtPauseSeconds;
        }
    }
}
