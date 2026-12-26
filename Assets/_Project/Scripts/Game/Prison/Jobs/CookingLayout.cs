namespace Hidden.Game
{
    // The kitchen: the recipe on the wall, the pot on the ledge and six boxes of ingredients by the thumb.
    public sealed class CookingLayout : JobLayout
    {
        public const int Boxes = 6;
        public const int MostSteps = 6;
        public const float RecipeFont = 44f;
        public const float StepFont = 40f;
        // Pixels per art unit.
        public const float StepUnit = 2.6f;
        public const float BoxUnit = 4.6f;
        public const float HeldUnit = 6f;
        public const float PotUnit = 8f;
        public const float HeldTurnDegrees = 10f;

        const int Columns = 3;
        const float CardX = 60f;
        const float CardY = 400f;
        const float CardWidth = 960f;
        const float CardHeight = 270f;
        const float BoxX = 60f;
        const float BoxY = 1270f;
        const float BoxWidth = 306f;
        const float BoxHeight = 420f;
        const float BoxPitchX = 327f;
        const float BoxPitchY = 440f;
        const float BoxLabelHeight = 70f;

        readonly int steps;

        public CookingLayout(float width, float height, int steps) : base(width, height)
        {
            this.steps = steps;
        }

        public Box Card => At(CardX, CardY, CardWidth, CardHeight);
        public Box CardTitle => At(CardX + 24f, CardY + 10f, CardWidth - 48f, 60f);
        public Box Step(int i) => At(CardX + CardWidth / steps * i + 8f, CardY + 76f, CardWidth / steps - 16f, CardHeight - 88f);
        // The middle of the ingredient, and of the tick that covers it once it is in.
        public Box StepIcon(int i) => Around(CardX + CardWidth / steps * (i + 0.5f), CardY + 140f, 0f, 0f);
        public Box StepNumber(int i) => At(CardX + CardWidth / steps * i + 8f, CardY + 206f, CardWidth / steps - 16f, 50f);
        // The pot's pivot: the middle of its foot, on the ledge.
        public Box Pot => At(540f, WallBottom, 0f, 0f);
        public Box PotFrame => At(270f, 700f, 540f, 484f);
        public Box Ingredient(int i) => Low(BoxX + i % Columns * BoxPitchX, BoxY + i / Columns * BoxPitchY, BoxWidth, BoxHeight);
        public Box IngredientLabel(int i) => Low(BoxX + i % Columns * BoxPitchX + 10f, BoxY + i / Columns * BoxPitchY + BoxHeight - BoxLabelHeight - 10f, BoxWidth - 20f, BoxLabelHeight);
        public Box IngredientIcon(int i) => LowAround(BoxX + i % Columns * BoxPitchX + BoxWidth / 2f, BoxY + i / Columns * BoxPitchY + 170f, 0f, 0f);

        // Letting go anywhere on the wall means the pot.
        public bool OverPot(float y) => y < Ledge.Y;
    }
}
