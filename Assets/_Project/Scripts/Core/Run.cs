using System;

namespace Hidden.Core
{
    // Lives, the weapon and the stun around the sims; each life is a fresh sim of the same level, which stays solvable because enemies are functions of time.
    public sealed class Run
    {
        readonly StealthConfig config;
        float pauseLeft;

        public GeneratedLevel Level { get; }
        public StealthSim Sim { get; private set; }
        public int Lives { get; private set; }
        // Fixed per life, so a stun keeps the taser out.
        public Weapon Weapon { get; private set; }
        public bool Over { get; private set; }

        public Run(GeneratedLevel level, StealthConfig config, int lives)
        {
            Level = level;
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
