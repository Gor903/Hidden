using Hidden.Core;

namespace Hidden.Game
{
    // The screen of a prisoner who wants to borrow.
    public sealed class LoanLayout : TalkLayout
    {
        public const float NoticedFont = 44f;
        public const float ClueFont = 42f;
        public const float AmountFont = 50f;
        public const float AmountBillHeight = 40f;
        public const float LendBillHeight = 52f;
        public const float LendGap = 22f;
        public const float CardBorder = 6f;
        public const float PropUnit = 7.2f;
        public const float NearTurn = 14f;
        public const float FarTurn = 34f;

        const float Pad = 30f;
        const float ClueHeight = 101f;
        const float CluePitch = 117f;
        const float DotSize = 30f;
        const float ClueTextX = 86f;
        const float CardGap = 20f;
        const float CardWidth = (Inner - (LoanDef.Cards - 1) * CardGap) / LoanDef.Cards;
        const float CardHeight = 120f;

        public LoanLayout(float width, float height) : base(width, height, 842f, 160f, 874f, 7f, 1016f, 252f) { }

        public Box Window => At(180f, 355f, 0f, 0f);
        public Box Prop => At(880f, 700f, 0f, 0f);

        public Box Noticed => At(Side, 1296f, Inner, 60f);
        public Box Clue(int i) => At(Side, 1366f + CluePitch * i, Inner, ClueHeight);
        public Box ClueDot => Inside(Pad, (ClueHeight - DotSize) / 2f, DotSize, DotSize);
        public Box ClueText => Inside(ClueTextX, 0f, Inner - ClueTextX - Pad, ClueHeight);

        public Box Card(int i) => At(Side + i * (CardWidth + CardGap), 1737f, CardWidth, CardHeight);
        public Box CardInside => Inside(CardBorder, CardBorder, CardWidth - 2f * CardBorder, CardHeight - 2f * CardBorder);

        public Box Lend => Button(230f);
        public Box Refuse => Button(64f);
    }
}
