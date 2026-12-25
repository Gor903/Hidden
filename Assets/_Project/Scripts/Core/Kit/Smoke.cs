using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // One cloud on the floor; it is reused once it has cleared, so a second can allocates nothing.
    public sealed class SmokeCloud
    {
        float seconds;
        float lasts;

        public Vec2 At { get; private set; }
        public float Radius { get; private set; }
        // The share of its time still to come, from 1 down to 0.
        public float Left => lasts > 0f ? Math.Max(0f, 1f - seconds / lasts) : 0f;
        public float Seconds => seconds;
        public float SecondsLeft => Math.Max(0f, lasts - seconds);
        public bool Thick => seconds < lasts;

        internal void Start(Vec2 at, float radius, float lasts)
        {
            At = at;
            Radius = radius;
            this.lasts = lasts;
            seconds = 0f;
        }

        internal void Tick(float dt)
        {
            if (Thick) seconds += dt;
        }
    }

    // All smoke of one life: nobody sees into a cloud, out of it or through it.
    public sealed class Smoke
    {
        readonly List<SmokeCloud> clouds = new List<SmokeCloud>();

        public IReadOnlyList<SmokeCloud> Clouds => clouds;

        public void Add(Vec2 at, float radius, float seconds)
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                if (clouds[i].Thick) continue;
                clouds[i].Start(at, radius, seconds);
                return;
            }
            var made = new SmokeCloud();
            made.Start(at, radius, seconds);
            clouds.Add(made);
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < clouds.Count; i++) clouds[i].Tick(dt);
        }

        // Distance along unitDir to the nearest cloud, zero from inside one, or max if the air is clear.
        public float Cast(Vec2 origin, Vec2 unitDir, float max)
        {
            float nearest = max;
            for (int i = 0; i < clouds.Count; i++)
            {
                if (!clouds[i].Thick) continue;
                Vec2 toCentre = clouds[i].At - origin;
                float radius = clouds[i].Radius;
                float outside = Vec2.Dot(toCentre, toCentre) - radius * radius;
                if (outside <= 0f) return 0f;
                float along = Vec2.Dot(toCentre, unitDir);
                float under = along * along - outside;
                if (along <= 0f || under < 0f) continue;
                nearest = Math.Min(nearest, along - (float)Math.Sqrt(under));
            }
            return nearest;
        }

        public bool Hides(Vec2 from, Vec2 to)
        {
            Vec2 d = to - from;
            float distance = d.Length;
            // On one spot there is no direction, only inside or outside.
            if (distance <= 0f) return Cast(from, new Vec2(1f, 0f), 1f) <= 0f;
            return Cast(from, d * (1f / distance), distance) < distance;
        }
    }
}
