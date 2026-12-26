namespace Hidden.Core
{
    // What one run has picked up; it outlives a lost life and is paid only on escape.
    public sealed class Loot
    {
        // A stream of its own, so what guards carry never changes where they walk.
        const ulong StealSalt = 0x5354454C4D4E5931UL;

        // What each guard still has on him, already at this level's share; an empty pocket is zero.
        readonly int[] pockets;
        readonly float reach;
        readonly Cell? envelope;
        readonly Cell? thing;

        public int EnvelopeWorth { get; }
        public bool EnvelopeTaken { get; private set; }
        public bool EnvelopeWaits => envelope.HasValue && !EnvelopeTaken;
        // The thing a prisoner misses, or null in a run that hides none.
        public string Thing { get; }
        public bool ThingTaken { get; private set; }
        public bool ThingWaits => Thing != null && !ThingTaken;
        public int Stolen { get; private set; }
        public int Thefts { get; private set; }
        public int LastGuard { get; private set; } = -1;
        public int LastAmount { get; private set; }

        // With no pay there is nothing to take.
        internal Loot(GeneratedLevel level, LevelPay pay)
        {
            pockets = new int[pay == null ? 0 : Guards(level)];
            if (pay == null) return;
            envelope = level.Envelope;
            EnvelopeWorth = pay.Envelope;
            thing = level.Thing;
            if (thing.HasValue) Thing = pay.Thing;
            reach = pay.Steal.rangeCells;
            var rng = new Rng(level.Seed ^ StealSalt);
            for (int i = 0; i < pockets.Length; i++) pockets[i] = pay.Share(rng.Range(pay.Steal.min, pay.Steal.max));
        }

        static int Guards(GeneratedLevel level)
        {
            int count = 0;
            foreach (EnemySpec enemy in level.Enemies)
                if (enemy.Kind == EnemyKind.Patrol) count++;
            return count;
        }

        // Called after every tick; one guard at a time, so each theft is seen.
        internal void Take(StealthSim sim)
        {
            if (sim.Outcome != Outcome.Playing) return;
            if (EnvelopeWaits && Cell.Of(sim.PlayerPosition) == envelope.Value) EnvelopeTaken = true;
            if (ThingWaits && Cell.Of(sim.PlayerPosition) == thing.Value) ThingTaken = true;
            for (int i = 0; i < pockets.Length; i++)
            {
                if (pockets[i] == 0 || !sim.CanRob(i, reach)) continue;
                LastGuard = i;
                LastAmount = pockets[i];
                Stolen += pockets[i];
                Thefts++;
                pockets[i] = 0;
                return;
            }
        }
    }
}
