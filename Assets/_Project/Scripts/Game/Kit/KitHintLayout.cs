using System;

namespace Hidden.Game
{
    // Where the hint of a level goes, in screen pixels from the bottom left: under the board, from the left edge to the first button. Its size follows the screen's width, not the buttons, which shrink on a short screen.
    public readonly struct KitHintLayout
    {
        const float ConceptWidth = 1080f;
        const float FontPixels = 48f;
        const float SmallestFontPixels = 38f;
        const float Side = 48f;
        const float ButtonGap = 24f;
        const float BoardGap = 12f;
        const float Bottom = 12f;
        const float Height = 300f;

        public readonly float X;
        public readonly float Y;
        public readonly float W;
        public readonly float H;
        public readonly float Font;
        // A long hint may shrink to this and no further.
        public readonly float SmallestFont;

        // `right` is the left edge of the first button on screen, or the safe area's right edge when there is none.
        public KitHintLayout(float width, float insetLeft, float insetBottom, float right, float belowBoard)
        {
            float scale = width / ConceptWidth;
            Font = FontPixels * scale;
            SmallestFont = SmallestFontPixels * scale;
            X = insetLeft + Side * scale;
            W = right - ButtonGap * scale - X;
            float free = belowBoard - insetBottom - (BoardGap + Bottom) * scale;
            H = Math.Min(free, Height * scale);
            // Upright in the middle of the free strip, so it lines up with the buttons.
            Y = insetBottom + Bottom * scale + (free - H) / 2f;
        }
    }
}
