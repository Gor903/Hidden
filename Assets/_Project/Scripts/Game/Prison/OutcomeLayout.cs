namespace Hidden.Game
{
    // The screen of a prisoner who pays: for his thing, his loan, or not at all.
    public sealed class OutcomeLayout : TalkLayout
    {
        public const float GainFont = 50f;
        public const float GainBillHeight = 50f;
        public const float NoteFont = 40f;
        // The bill in his hand, turned like the hand.
        public const float BillUnit = 5.4f;
        public const float BillTurn = -10f;
        public const float PaidNearTurn = -12f;
        public const float LiedNearTurn = -62f;
        public const float FarTurn = 62f;

        const float GainWidth = 400f;

        public OutcomeLayout(float width, float height) : base(width, height, 832f, 180f, 944.8f, 7.4f, 1012f, 184f) { }

        public Box Bill => At(738f, 640f, 0f, 0f);
        public Box Gain => At(Side + Inner - GainWidth, 230f, GainWidth, 70f);
        public Box Note => At(Side, 1240f, Inner, 120f);
        public Box Ok => Button(70f);
    }
}
