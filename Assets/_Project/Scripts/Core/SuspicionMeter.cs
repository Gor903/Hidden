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

        public void Tick(float exposure, float dt)
        {
            float rate = exposure > 0f ? exposure / config.fillSeconds : -1f / config.drainSeconds;
            Set(Value + rate * dt);
        }

        public void Fill() => Value = 1f;

        public void Set(float value) => Value = Math.Max(0f, Math.Min(1f, value));
    }
}
