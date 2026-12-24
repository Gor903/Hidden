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
        float downgradeSeconds;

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
                if (wanted == Kind) downgradeSeconds = 0f;
                // An alarm that drops for a frame must not shrink the ! to a ?; a rise to ! is never delayed.
                else if (Kind == BadgeKind.Alert && wanted == BadgeKind.Question)
                {
                    downgradeSeconds += dt;
                    if (downgradeSeconds >= config.badgeHoldSeconds) Show(wanted);
                }
                else Show(wanted);
            }
            age = Math.Min(age + dt, config.badgePopSeconds);
        }

        void Show(BadgeKind kind)
        {
            Kind = kind;
            age = 0f;
            downgradeSeconds = 0f;
        }
    }
}
