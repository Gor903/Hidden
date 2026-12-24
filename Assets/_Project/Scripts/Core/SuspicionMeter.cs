using System;

namespace Hidden.Core
{
    // 0 is calm, 1 is a full alert; filling and draining are linear in time.
    public sealed class SuspicionMeter
    {
        readonly SuspicionConfig config;

        public float Value { get; private set; }

        public SuspicionMeter(SuspicionConfig config)
        {
            this.config = config;
        }

        // A dull zone passes a ceiling: it fills the meter that far and holds it, but never beyond.
        public void Tick(float exposure, float dt, float ceiling = 1f)
        {
            if (exposure <= 0f) Set(Value - dt / config.drainSeconds);
            else Set(Math.Max(Value, Math.Min(ceiling, Value + exposure * dt / config.fillSeconds)));
        }

        public void Fill() => Value = 1f;

        public void Set(float value) => Value = Math.Max(0f, Math.Min(1f, value));
    }
}
