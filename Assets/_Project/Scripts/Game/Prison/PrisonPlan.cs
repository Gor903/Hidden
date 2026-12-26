namespace Hidden.Game
{
    // Turns the concept's pixels into the prison's cells; the drawn block is half a wall smaller on every side than the map.
    public static class PrisonPlan
    {
        public const float PixelsPerCell = 83.5f;
        public const float BlockWidth = 1080f;
        public const float BlockHeight = 1710f;
        // Where the block starts under the header.
        public const float BlockY = 192f;
        public const float MapWidth = 13f;
        public const float MapHeight = 21f;
        public const float CellWidth = 410f;
        public const float CellHeight = 294f;
        public const float BarsWidth = 20f;
        // Concept pixels per art unit of the furniture, the props and the letters.
        public const float FurniturePixels = 2f;
        // Concept pixels per art unit of the gift envelope on his bed.
        public const float GiftPixels = 1.35f;
        // Concept pixels per art unit of the picture on a request bubble, and how far above the bubble's middle it sits.
        public const float BubbleIconPixels = 1.35f;
        public const float BubbleIconUp = 6f;
        // The darker face of the wall at the top of a cell.
        public const float FrontHeight = 18f;
        public const float DoorwayHeight = 102f;

        const float LeftX = 40f;
        const float RightX = 630f;
        const float FirstCellY = 232f;
        const float CellPitch = 334f;
        const float BedLeft = 14f;
        const float BedRight = 298f;
        const float PropLeft = 348f;
        const float PropRight = 66f;
        const float PropDown = 116f;
        const float DoorwayDown = 160f;
        const float GiftRight = 49f;
        const float GiftDown = 90f;
        const float LetterLeft = -104f;
        const float LetterRight = 96f;
        const float LetterUp = 44f;

        public static float X(float px) => MapWidth / 2f + (px - BlockWidth / 2f) / PixelsPerCell;

        public static float Y(float px) => MapHeight / 2f - (px - BlockY - BlockHeight / 2f) / PixelsPerCell;

        public static float Cells(float px) => px / PixelsPerCell;

        public static bool OnTheLeft(int room) => room % 2 == 0;

        // Top left corner of a cell, in the concept's pixels.
        public static float CellX(int room) => OnTheLeft(room) ? LeftX : RightX;

        public static float CellY(int room) => FirstCellY + CellPitch * (room / 2);

        // Middle of the bars between a cell and the corridor.
        public static float BarsX(int room) => OnTheLeft(room) ? LeftX + CellWidth + BarsWidth / 2f : RightX - BarsWidth / 2f;

        // Where whoever lives in a cell stands, in the concept's pixels; on the left he is further from the bars than on the right.
        public static float FeetX(int room) => CellX(room) + (OnTheLeft(room) ? 232f : 178f);

        public static float FeetY(int room) => CellY(room) + 264f;

        // Where a cell's bed starts, and the locker or the prop stands (the prop a little lower), in the concept's pixels.
        public static float BedX(int room) => CellX(room) + (OnTheLeft(room) ? BedLeft : BedRight);

        public static float PropX(int room) => CellX(room) + (OnTheLeft(room) ? PropLeft : PropRight);

        public static float PropY(int room) => CellY(room) + PropDown;

        // The top of the gap in the bars where the cell's door is.
        public static float DoorwayY(int room) => CellY(room) + DoorwayDown;

        // The middle of the gift envelope, on the pillow end of his bed, in the concept's pixels.
        public static float GiftX => BedX(0) + GiftRight;

        public static float GiftY => CellY(0) + GiftDown;

        // The middle of a request bubble over a prisoner's head, on the side that has room.
        public static float LetterX(int room) => FeetX(room) + (OnTheLeft(room) ? LetterLeft : LetterRight);

        public static float LetterY(int room) => FeetY(room) - LetterUp;

        // The way back from a place on the map to the concept's pixels.
        public static float PixelX(float x) => BlockWidth / 2f + (x - MapWidth / 2f) * PixelsPerCell;

        public static float PixelY(float y) => BlockY + BlockHeight / 2f - (y - MapHeight / 2f) * PixelsPerCell;
    }
}
