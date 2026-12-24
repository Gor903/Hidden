using System;

namespace Hidden.Game
{
    // A looping step cycle from four keys; the keys sit where the near leg is at its extremes and where it passes the body.
    public sealed class GaitClip
    {
        const float HalfCycle = 0.5f;
        const float DegreesToRadians = (float)(Math.PI / 180.0);

        readonly FigurePose[] keys = new FigurePose[4];
        readonly float[] at = new float[4];

        public GaitClip(in FigurePose k0, in FigurePose k1, in FigurePose k2, in FigurePose k3)
        {
            keys[0] = k0;
            keys[1] = k1;
            keys[2] = k2;
            keys[3] = k3;

            float s0 = Sin(k0.NearLeg);
            // Placing the pass key where the planted foot has covered its share keeps that foot moving at a near-constant speed.
            PassAt = HalfCycle * (s0 - Sin(k1.NearLeg)) / (s0 - Sin(k2.NearLeg));
            StrideUnits = 2f * FigureRig.FootLength * (s0 - Sin(k2.NearLeg));
            at[0] = 0f;
            at[1] = PassAt;
            at[2] = HalfCycle;
            at[3] = HalfCycle + PassAt;
        }

        public float PassAt { get; }
        public float StrideUnits { get; }

        public FigurePose Evaluate(float phase)
        {
            phase -= (float)Math.Floor(phase);
            int from = phase >= at[3] ? 3 : phase >= at[2] ? 2 : phase >= at[1] ? 1 : 0;
            int to = (from + 1) & 3;
            float start = at[from];
            float end = from == 3 ? 1f : at[to];
            return FigurePose.Lerp(keys[from], keys[to], (phase - start) / (end - start));
        }

        static float Sin(float degrees) => (float)Math.Sin(degrees * DegreesToRadians);
    }
}
