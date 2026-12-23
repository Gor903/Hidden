using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Each corner: walk the leg, wait facing along it, then turn in place to the next leg's heading.
    public sealed class PatrolSchedule : ICalmMotion
    {
        readonly Vec2[] corners;
        readonly float[] headings;
        readonly float[] legSeconds;
        readonly float[] turnSeconds;
        readonly float waitSeconds;
        readonly float turnSpeed;
        readonly float phaseSeconds;

        public float Period { get; }

        public PatrolSchedule(IReadOnlyList<Vec2> loop, float speed, float wait, float turnSpeed, float phaseSeconds)
        {
            if (loop == null || loop.Count < 2) throw new ArgumentException("A patrol needs at least two corners.");
            if (speed <= 0f || turnSpeed <= 0f) throw new ArgumentException("Patrol speed and turn speed must be positive.");
            int n = loop.Count;
            corners = new Vec2[n];
            for (int i = 0; i < n; i++) corners[i] = loop[i];
            this.waitSeconds = wait;
            this.turnSpeed = turnSpeed;
            this.phaseSeconds = phaseSeconds;

            headings = new float[n];
            legSeconds = new float[n];
            turnSeconds = new float[n];
            float heading = 0f;
            for (int i = 0; i < n; i++)
            {
                Vec2 d = corners[(i + 1) % n] - corners[i];
                if (d.Length > 0f) heading = d.AngleDegrees;
                headings[i] = heading;
                legSeconds[i] = d.Length / speed;
            }
            float total = 0f;
            for (int i = 0; i < n; i++)
            {
                turnSeconds[i] = Math.Abs(Angles.Delta(headings[i], headings[(i + 1) % n])) / turnSpeed;
                total += legSeconds[i] + waitSeconds + turnSeconds[i];
            }
            if (total <= 0f) throw new ArgumentException("A patrol loop must have some length.");
            Period = total;
        }

        public Pose PoseAt(float time)
        {
            double t = (time + phaseSeconds) % Period;
            if (t < 0) t += Period;
            float rest = (float)t;
            int n = corners.Length;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                if (rest < legSeconds[i])
                {
                    float f = legSeconds[i] > 0f ? rest / legSeconds[i] : 0f;
                    return new Pose(Vec2.Lerp(corners[i], corners[next], f), headings[i]);
                }
                rest -= legSeconds[i];
                if (rest < waitSeconds) return new Pose(corners[next], headings[i]);
                rest -= waitSeconds;
                if (rest < turnSeconds[i])
                {
                    float delta = Angles.Delta(headings[i], headings[next]);
                    return new Pose(corners[next], Angles.Wrap(headings[i] + Math.Sign(delta) * turnSpeed * rest));
                }
                rest -= turnSeconds[i];
            }
            return new Pose(corners[0], headings[0]);
        }
    }
}
