using System;
using Hidden.Core;

namespace Hidden.Game
{
    public enum Facing4 { Right, Back, Left, Front }

    public static class FacingPicker
    {
        const float QuarterTurn = 90f;
        const float HalfQuarter = 45f;

        public static float Centre(Facing4 f)
        {
            switch (f)
            {
                case Facing4.Back: return QuarterTurn;
                case Facing4.Left: return 2f * QuarterTurn;
                case Facing4.Front: return -QuarterTurn;
                default: return 0f;
            }
        }

        public static Facing4 Nearest(float degrees)
        {
            float d = Angles.Wrap(degrees);
            if (Math.Abs(d) <= HalfQuarter) return Facing4.Right;
            if (Math.Abs(d) > 3f * HalfQuarter) return Facing4.Left;
            return d > 0f ? Facing4.Back : Facing4.Front;
        }

        // The hysteresis keeps a facing that jitters on a boundary from flipping the drawn view every frame.
        public static Facing4 Pick(Facing4 current, float degrees, float hysteresis)
        {
            if (Math.Abs(Angles.Delta(Centre(current), degrees)) <= HalfQuarter + hysteresis) return current;
            return Nearest(degrees);
        }

        // How far above the horizontal the facing points, positive up, for the side views only.
        public static float Raise(Facing4 f, float degrees)
        {
            float r = Angles.Delta(Centre(f), degrees);
            if (f == Facing4.Right) return r;
            return f == Facing4.Left ? -r : 0f;
        }
    }
}
