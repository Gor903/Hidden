using System;

namespace Hidden.Core
{
    // A fixed mount that swings sinusoidally around a centre heading.
    public sealed class CameraSweep : ICalmMotion
    {
        readonly Vec2 at;
        readonly float centre;
        readonly float amplitude;
        readonly float period;
        readonly float phase01;

        public CameraSweep(Vec2 at, float centre, float amplitude, float period, float phase01)
        {
            if (period <= 0f) throw new ArgumentException("Camera period must be positive.");
            this.at = at;
            this.centre = centre;
            this.amplitude = amplitude;
            this.period = period;
            this.phase01 = phase01;
        }

        public Pose PoseAt(float time)
        {
            double turns = time / period + phase01;
            float facing = centre + amplitude * (float)Math.Sin(2.0 * Math.PI * turns);
            return new Pose(at, facing);
        }
    }
}
