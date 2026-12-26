using System;

namespace Hidden.Core
{
    // The garden: every plant dries at its own time and stops drying once it is watered; one that dries up ends the try.
    public sealed class PlantCare : JobTask
    {
        const int Nobody = -1;
        // Water or time this close to the end counts as the end, whatever the arithmetic rounds to.
        const float Trace = 1e-4f;

        readonly float[] left;
        readonly float[] water;
        readonly float longest;
        readonly float waterSeconds;
        int poured = Nobody;
        // What the last plant to flower still had; a zero on the clock would look like a lost try.
        float spare;

        public override int Total => left.Length;
        // The seconds the plant that dries next still has.
        public override int ClockSeconds => (int)Math.Ceiling(Math.Max(0f, Shortest() - Trace));

        public PlantCare(GardenConfig config, ulong seed)
        {
            if (config.plants < 1 || !(config.firstSeconds > 0f) || config.stepSeconds < 0f || !(config.waterSeconds > 0f)) throw new ArgumentException("The garden needs plants and time to water them.");
            waterSeconds = config.waterSeconds;
            longest = config.firstSeconds + config.stepSeconds * (config.plants - 1);
            left = new float[config.plants];
            water = new float[config.plants];
            for (int i = 0; i < left.Length; i++) left[i] = config.firstSeconds + config.stepSeconds * i;
            new Rng(seed).Shuffle(left);
        }

        // The time a plant still has, as a share of the longest any starts with, so the shortest bar is always the next to dry.
        public float Moist(int plant) => left[plant] / longest;

        // How much of its water a plant has got.
        public float Water(int plant) => water[plant];

        public bool Watered(int plant) => water[plant] >= 1f - Trace;

        public bool Dry(int plant) => left[plant] <= Trace;

        // The plant to go to: the one that dries first, or -1 once all are watered.
        public int Next
        {
            get
            {
                int next = Nobody;
                for (int i = 0; i < left.Length; i++)
                    if (!Watered(i) && (next == Nobody || left[i] < left[next])) next = i;
                return next;
            }
        }

        // What is being watered does not dry, so it only counts when nothing else is left to.
        float Shortest()
        {
            int next = Nobody;
            for (int i = 0; i < left.Length; i++)
                if (!Watered(i) && i != poured && (next == Nobody || left[i] < left[next])) next = i;
            if (next == Nobody) next = Next;
            return next == Nobody ? spare : left[next];
        }

        // The can is over that plant from now on, or over none with -1 or any place that is no plant.
        public void Pour(int plant) => poured = plant >= 0 && plant < left.Length ? plant : Nobody;

        protected override void Advance(float dt)
        {
            if (poured != Nobody && !Watered(poured))
            {
                water[poured] = Math.Min(1f, water[poured] + dt / waterSeconds);
                if (Watered(poured))
                {
                    Count++;
                    spare = left[poured];
                }
            }
            for (int i = 0; i < left.Length; i++)
            {
                // What is being watered does not dry meanwhile.
                if (i == poured || Watered(i)) continue;
                left[i] = Math.Max(0f, left[i] - dt);
                if (Dry(i)) TimeUp = true;
            }
        }
    }
}
