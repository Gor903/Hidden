using System;
using Hidden.Core;

namespace Hidden.Game
{
    // Where the two round item buttons go, in screen pixels from the bottom left; the numbers are the concept's 1080x2400 pixels.
    public readonly struct KitButtonsLayout
    {
        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float ButtonSize = 232f;
        const float ButtonGap = 32f;
        const float Right = 48f;
        const float Bottom = 110f;
        // Kept free between the buttons and the board.
        const float BoardGap = 16f;
        // About a finger's width on a phone as wide as the concept.
        const float MinSize = 120f;

        public readonly float Unit;
        public readonly float Size;
        readonly float right;
        readonly float bottom;

        // `belowBoard` is the free height under the level; on a short screen the buttons shrink to stay off it.
        public KitButtonsLayout(float width, float height, float insetRight, float insetBottom, float belowBoard)
        {
            float unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            float natural = (Bottom + ButtonSize + BoardGap) * unit;
            float smallest = MinSize * width / ConceptWidth / ButtonSize;
            Unit = Math.Min(unit, Math.Max(smallest, unit * Math.Min(1f, (belowBoard - insetBottom) / natural)));
            Size = ButtonSize * Unit;
            right = width - insetRight - Right * unit;
            bottom = insetBottom + Bottom * Unit;
        }

        public Vec2 Centre(int place) => new Vec2(
            right - Size / 2f - (KitPad.Places - 1 - place) * (Size + ButtonGap * Unit), bottom + Size / 2f);
    }
}
