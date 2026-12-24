using System;

namespace Hidden.Game
{
    public enum BadgeKind { None, Question, Alert }

    // The "?" or "!" over a head: it pops in when its kind changes and lingers briefly so a flickering meter does not strobe.
    public sealed class BadgeState
    {
        readonly AnimConfig config;
        float age;
        float noneSeconds;

        public BadgeState(AnimConfig config)
        {
            this.config = config;
        }

        public BadgeKind Kind { get; private set; }

        public float Scale
        {
            get
            {
                if (Kind == BadgeKind.None) return 0f;
                float u = age / config.badgePopSeconds;
                float peak = 1f + config.badgeOvershoot;
                if (u >= 1f) return 1f;
                if (u < config.badgePeakAt) return peak * u / config.badgePeakAt;
                return peak + (1f - peak) * (u - config.badgePeakAt) / (1f - config.badgePeakAt);
            }
        }

        public void Tick(BadgeKind wanted, float dt)
        {
            if (wanted == BadgeKind.None)
            {
                noneSeconds += dt;
                if (noneSeconds >= config.badgeHoldSeconds) Kind = BadgeKind.None;
            }
            else
            {
                noneSeconds = 0f;
                if (wanted != Kind)
                {
                    Kind = wanted;
                    age = 0f;
                }
            }
            age = Math.Min(age + dt, config.badgePopSeconds);
        }
    }
}
