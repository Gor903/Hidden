using System;
using Hidden.Core;

namespace Hidden.Game
{
    // The countdown wedge: clockwise from the top it shows the share that is left.
    public static class PieShape
    {
        const float Top = (float)Math.PI / 2f;
        const float FullTurn = 2f * (float)Math.PI;

        // The centre first, then the rim counter-clockwise, which is the order ConeMesh fills.
        public static void Outline(Vec2 centre, float radius, float share, Vec2[] outline)
        {
            outline[0] = centre;
            int last = outline.Length - 1;
            float from = Top - FullTurn * share;
            for (int i = 1; i <= last; i++)
            {
                float angle = from + FullTurn * share * (i - 1) / (last - 1);
                outline[i] = centre + new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
            }
        }
    }
}
