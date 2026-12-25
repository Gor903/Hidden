using System;

namespace Hidden.Game
{
    public enum FigureClip { Idle, Turn, Sneak, Walk, Run, Startle, Hide, Look, Aim, Catch, Caught, Down, Escaped, Shocked, HandsUp, Fallen }

    // The poses of every clip; angles follow the concept strip, and a gait is a cycle where the rest are timed.
    public static class ClipLibrary
    {
        const float LookWindowStart = 0.5f;
        const float TwoPi = (float)(2.0 * Math.PI);

        static readonly GaitClip Walk = new GaitClip(
            new FigurePose(25, -25, -25, 25), new FigurePose(5, -5, -5, 5, lift: 2),
            new FigurePose(-25, 25, 25, -25), new FigurePose(-5, 5, 5, -5, lift: 2));

        static readonly GaitClip Run = new GaitClip(
            new FigurePose(45, -45, -60, 60, lean: 14), new FigurePose(18, -22, -25, 25, lean: 14, lift: 6),
            new FigurePose(-45, 45, 60, -60, lean: 14), new FigurePose(-22, 18, 25, -25, lean: 14, lift: 6));

        static readonly GaitClip Sneak = new GaitClip(
            new FigurePose(40, -32, -20, 10, lean: 30, lift: -2), new FigurePose(16, -12, -10, 5, lean: 30, lift: -1),
            new FigurePose(-32, 40, 10, -20, lean: 30, lift: -2), new FigurePose(-12, 16, 5, -10, lean: 30, lift: -1));

        static readonly GaitClip Turn = new GaitClip(
            new FigurePose(12, -12, -5, 5), new FigurePose(2, -2, -1, 1, lift: 1),
            new FigurePose(-12, 12, 5, -5), new FigurePose(-2, 2, 1, -1, lift: 1));

        static readonly FigurePose Hit = new FigurePose(4, -4, 20, -20);
        // Both arms up and out, for the end screen.
        public static readonly FigurePose Cheer = new FigurePose(nearArm: 180f, farArm: 180f, armSpread: 30f);

        static readonly FigurePose Lying = new FigurePose(-84, -88, 175, 195, lean: 90);

        // Null for a clip that is not a cycle.
        public static GaitClip Gait(FigureClip clip)
        {
            switch (clip)
            {
                case FigureClip.Walk: return Walk;
                case FigureClip.Run: return Run;
                case FigureClip.Sneak: return Sneak;
                case FigureClip.Turn: return Turn;
                default: return null;
            }
        }

        public static FigurePose Evaluate(FigureClip clip, float phase, float seconds, bool looksAround, AnimConfig c)
        {
            switch (clip)
            {
                case FigureClip.Walk: return Walk.Evaluate(phase);
                case FigureClip.Run: return Run.Evaluate(phase);
                case FigureClip.Sneak: return Sneak.Evaluate(phase);
                case FigureClip.Turn: return Turn.Evaluate(phase);
                case FigureClip.Idle:
                    return new FigurePose(4, -4, 3, -3, upperLift: Breath(seconds, c), headTurn: HeadTurn(seconds, looksAround, c));
                case FigureClip.Hide:
                    return new FigurePose(35, -35, -15, 15, lean: 36, lift: -3, upperLift: Breath(seconds, c), legScale: 0.6f,
                        headTurn: HeadTurn(seconds, looksAround, c));
                case FigureClip.Look: return new FigurePose(8, -8, 0, -5, upperLift: Breath(seconds, c));
                // No breath: the arm that points the gun is steady.
                case FigureClip.Aim: return new FigurePose(16, -16, 62, 90, lean: 4);
                case FigureClip.Down: return Down(seconds, c);
                case FigureClip.Fallen: return Fallen(seconds, c);
                case FigureClip.Catch: return new FigurePose(25, -25, 85, 75, lean: 15, upperLift: Breath(seconds, c));
                case FigureClip.HandsUp: return new FigurePose(4, -4, 200, 150, upperLift: Breath(seconds, c), armSpread: 38f);
                case FigureClip.Caught: return new FigurePose(4, -4, 165, 150, lean: -6, upperLift: Breath(seconds, c), armSpread: 20f);
                case FigureClip.Escaped: return Escaped(seconds, c);
                case FigureClip.Shocked: return Shocked(seconds, c);
                case FigureClip.Startle: return Startle(phase, seconds, c);
                default: throw new ArgumentOutOfRangeException(nameof(clip));
            }
        }

        static float Breath(float seconds, AnimConfig c) => c.breathUnits * (float)Math.Sin(TwoPi * seconds / c.breathSeconds);

        // One glance each way inside a cycle, so a still figure looks alive without ever staring.
        static int HeadTurn(float seconds, bool looksAround, AnimConfig c)
        {
            if (!looksAround) return 0;
            float t = seconds % c.lookSeconds;
            float first = LookWindowStart * c.lookSeconds;
            if (t >= first && t < first + c.lookHoldSeconds) return -1;
            if (t >= first + c.lookHoldSeconds && t < first + 2f * c.lookHoldSeconds) return 1;
            return 0;
        }

        static FigurePose Escaped(float seconds, AnimConfig c)
        {
            float s = Math.Abs((float)Math.Sin(Math.PI * seconds / c.cheerSeconds));
            return new FigurePose(4, -4, 160, 160, lift: c.cheerHopUnits * s, armSpread: 20f + c.cheerArmDegrees * s);
        }

        // Stiff arms jerk in turn and the feet hop, but he stays upright.
        static FigurePose Shocked(float seconds, AnimConfig c)
        {
            float s = (float)Math.Sin(TwoPi * c.shakeHertz * seconds);
            return new FigurePose(6, -6, 35 + c.shakeDegrees * s, 35 - c.shakeDegrees * s, lift: c.shakeUnits * Math.Abs(s),
                upperLift: c.shakeUnits * s, armSpread: 35 + c.shakeDegrees * s);
        }

        // Falls faster and faster, then lies still.
        static FigurePose Down(float seconds, AnimConfig c)
        {
            float u = Math.Min(1f, seconds / c.downSeconds);
            return FigurePose.Lerp(Hit, Lying, u * u);
        }

        // A guard drops straight onto his back, seen from the front with his arms thrown out; the roll is toward the right, the sign comes from his facing.
        static FigurePose Fallen(float seconds, AnimConfig c)
        {
            float u = Math.Min(1f, seconds / c.downSeconds);
            return new FigurePose(armSpread: Lerp(FigurePose.DefaultArmSpread, c.fallenArmSpread, u * u), roll: c.fallenRollDegrees * u * u);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        static FigurePose Startle(float phase, float seconds, AnimConfig c)
        {
            FigurePose run = Run.Evaluate(phase);
            float u = Math.Min(1f, seconds / c.startleSeconds);
            return new FigurePose(run.NearLeg, run.FarLeg, 60, 60, lean: -c.startleLeanDegrees,
                lift: run.Lift + c.startleHopUnits * (float)Math.Sin(Math.PI * u));
        }
    }
}
