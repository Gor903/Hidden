using System;
using System.Collections.Generic;

namespace Hidden.Game
{
    // Where every piece of the level list goes, y down from the top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class LevelsLayout
    {
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float NameFont = 52f;
        public const float LineFont = 38f;
        public const float RewardFont = 36f;
        public const float ButtonFont = 42f;
        public const float NeedFont = 38f;
        public const float NeedIconPixels = 104f;
        public const float RewardIconPixels = 44f;
        public const float BillWidth = 38f;
        public const float BillGap = 14f;

        const float MinTap = 120f;
        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 400f;
        const float BalanceWidth = 440f;
        const float Side = 40f;
        const float ListY = 232f;
        const float Gap = 26f;
        const float CardWidth = ConceptWidth - 2f * Side;
        const float PlainHeight = 240f;
        const float NeedsHeight = 490f;
        const float Inset = 34f;
        const float PlayWidth = 190f;
        const float ButtonHeight = 90f;
        const float RewardWidth = 132f;
        const float RewardHeight = 52f;
        const float RewardGap = 12f;
        const float NeedY = 168f;
        const float NeedHeight = 176f;
        const float NeedGap = 24f;
        const float NeedInset = 20f;
        const float ButtonsY = 370f;
        const float ButtonsGap = 22f;
        const float BuyShare = 1.3f / 2.3f;
        const float BorderPixels = 6f;

        readonly float width;
        readonly float columnX;
        readonly float tap;
        readonly float[] tops;
        readonly bool[] needs;

        public float Unit { get; }

        // One entry per level: whether its card shows the items it needs.
        public LevelsLayout(float width, float height, IReadOnlyList<bool> showsNeeds)
        {
            this.width = width;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            tap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;
            tops = new float[showsNeeds.Count];
            needs = new bool[showsNeeds.Count];
            float y = ListY;
            for (int i = 0; i < tops.Length; i++)
            {
                tops[i] = y;
                needs[i] = showsNeeds[i];
                y += HeightOf(i) + Gap;
            }
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box BackIcon => At(HeaderInset, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(columnX, 0f, Math.Max(BackTapWidth * Unit, tap), HeaderHeight * Unit);
        public Box Title => At(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);
        public float Border => BorderPixels * Unit;

        public Box Card(int i) => At(Side, tops[i], CardWidth, HeightOf(i));

        // The pieces of a card are measured from the card's own corner.
        public Box Name(int i) => needs[i] ? InCard(Inset, 26f, RewardX(0) - Inset - RewardGap, 66f) : InCard(Inset, 26f, PlainWords, 66f);
        public Box Line(int i) => needs[i] ? InCard(Inset, 98f, CardWidth - 2f * Inset, 54f) : InCard(Inset, 98f, PlainWords, 54f);

        // Under the words of a plain card, at the right of the name on one with items.
        public Box Reward(int i, int place) => needs[i]
            ? InCard(RewardX(place), 33f, RewardWidth, RewardHeight)
            : InCard(Inset + place * (RewardWidth + RewardGap), 164f, RewardWidth, RewardHeight);

        public Box Play(int i) => needs[i]
            ? InCard(Inset, ButtonsY, CardWidth - 2f * Inset, ButtonHeight)
            : InCard(CardWidth - Inset - PlayWidth, (PlainHeight - ButtonHeight) / 2f, PlayWidth, ButtonHeight);

        // Two item boxes side by side; a single one takes the left half.
        public Box Need(int place) => InCard(Inset + place * (NeedWidth + NeedGap), NeedY, NeedWidth, NeedHeight);

        // Measured from the item box's own corner.
        public Box NeedIcon => InCard(NeedInset, (NeedHeight - NeedIconPixels) / 2f, NeedIconPixels, NeedIconPixels);
        public Box NeedName => InCard(NeedWordsX, 14f, NeedWidth - NeedWordsX - NeedInset, 96f);
        public Box NeedOwned => InCard(NeedWordsX, 112f, NeedWidth - NeedWordsX - NeedInset, 50f);

        public Box Buy => InCard(Inset, ButtonsY, BuyWidth, ButtonHeight);
        // The row of a level he cannot afford while money can be bought: the three buttons share it.
        public Box BuyShort => InCard(Inset, ButtonsY, ShortBuyWidth, ButtonHeight);
        public Box EarnShort => InCard(Inset + ShortBuyWidth + ButtonsGap, ButtonsY, ShortEarnWidth, ButtonHeight);
        public Box GetMoney => InCard(Inset + ShortBuyWidth + ShortEarnWidth + 2f * ButtonsGap, ButtonsY, CardWidth - 2f * Inset - 2f * ButtonsGap - ShortBuyWidth - ShortEarnWidth, ButtonHeight);

        public Box Earn => InCard(Inset + BuyWidth + ButtonsGap, ButtonsY, CardWidth - 2f * Inset - ButtonsGap - BuyWidth, ButtonHeight);

        const float PlainWords = CardWidth - 3f * Inset - PlayWidth;
        const float NeedWidth = (CardWidth - 2f * Inset - NeedGap) / 2f;
        const float NeedWordsX = NeedInset + NeedIconPixels + NeedInset;
        const float ShortBuyWidth = 330f;
        const float ShortEarnWidth = 285f;
        const float BuyWidth = (CardWidth - 2f * Inset - ButtonsGap) * BuyShare;
        const int MostRewards = 3;

        static float RewardX(int place) => CardWidth - Inset - (MostRewards - place) * RewardWidth - (MostRewards - 1 - place) * RewardGap;

        float HeightOf(int i) => needs[i] ? NeedsHeight : PlainHeight;

        Box InCard(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
