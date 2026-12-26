using System;

namespace Hidden.Game
{
    // The mail room: ten holes on the wall in two rows of five, and the pile of letters by the thumb.
    public sealed class MailLayout : JobLayout
    {
        public const int Holes = 10;
        // Letters in sight in the pile, the top one first.
        public const int Pile = 3;
        public const float NumberFont = 64f;
        public const float LetterFont = 96f;
        // Pixels per art unit.
        public const float LetterUnit = 10f;
        public const float PostedUnit = 3.4f;
        // Degrees a held letter is turned.
        public const float HeldTurnDegrees = 6f;

        const int Columns = 5;
        const float HoleX = 60f;
        const float HoleY = 520f;
        const float HoleWidth = 180f;
        const float HoleHeight = 300f;
        const float HolePitchX = 195f;
        const float HolePitchY = 320f;
        const float PlateHeight = 84f;
        const float LetterX = 540f;
        const float LetterY = 1730f;
        const float PileStep = 26f;

        public MailLayout(float width, float height) : base(width, height)
        {
        }

        public Box Hole(int i) => At(HoleX + i % Columns * HolePitchX, HoleY + i / Columns * HolePitchY, HoleWidth, HoleHeight);
        // The dark opening above the number.
        public Box Opening(int i) => At(HoleX + i % Columns * HolePitchX + 14f, HoleY + i / Columns * HolePitchY + 14f, HoleWidth - 28f, HoleHeight - PlateHeight - 28f);
        public Box Number(int i) => At(HoleX + i % Columns * HolePitchX + 14f, HoleY + i / Columns * HolePitchY + HoleHeight - PlateHeight - 4f, HoleWidth - 28f, PlateHeight);
        public Box HoleFrame(int i) => Framed(Hole(i));
        // The middle of a letter; the ones below stick out a little higher.
        public Box Letter(int place) => LowAround(LetterX, LetterY - PileStep * place, 420f, 290f);

        // Letting go anywhere on the wall means the nearest hole; below it, none.
        public int HoleAt(float x, float y)
        {
            if (y >= Ledge.Y) return -1;
            int column = Math.Max(0, Math.Min(Columns - 1, (int)Math.Floor(((Across(x) * ConceptWidth) - HoleX + (HolePitchX - HoleWidth) / 2f) / HolePitchX)));
            return y < Hole(Columns).Y - (HolePitchY - HoleHeight) / 2f * Unit ? column : column + Columns;
        }
    }
}
