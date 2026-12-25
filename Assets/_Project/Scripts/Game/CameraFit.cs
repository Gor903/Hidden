using System;

namespace Hidden.Game
{
    // Where an orthographic camera must look so the whole level shows; no UnityEngine types so a plain runner can test it.
    public readonly struct CameraFrame
    {
        public readonly float OrthographicSize;
        public readonly float CenterX;
        public readonly float CenterY;

        public CameraFrame(float orthographicSize, float centerX, float centerY)
        {
            OrthographicSize = orthographicSize;
            CenterX = centerX;
            CenterY = centerY;
        }

        // Screen pixels from the bottom left, for what the canvas draws over a spot on the board.
        public float ScreenX(float worldX, float width, float height) => width / 2f + (worldX - CenterX) * PixelsPerCell(height);

        public float ScreenY(float worldY, float height) => height / 2f + (worldY - CenterY) * PixelsPerCell(height);

        float PixelsPerCell(float height) => height / (2f * OrthographicSize);
    }

    public static class CameraFit
    {
        public static CameraFrame Compute(float levelWidth, float levelHeight, float aspect, float topFraction)
        {
            if (levelWidth <= 0f) throw new ArgumentOutOfRangeException(nameof(levelWidth));
            if (levelHeight <= 0f) throw new ArgumentOutOfRangeException(nameof(levelHeight));
            if (aspect <= 0f) throw new ArgumentOutOfRangeException(nameof(aspect));
            if (topFraction < 0f || topFraction >= 1f) throw new ArgumentOutOfRangeException(nameof(topFraction));

            // Half the visible height is the size; the bar takes topFraction of the full height off the top.
            float forWidth = levelWidth / (2f * aspect);
            float forHeight = levelHeight / (2f * (1f - topFraction));
            float size = Math.Max(forWidth, forHeight);

            // Lifting the centre by half the bar centres the level in the space below it.
            return new CameraFrame(size, levelWidth / 2f, levelHeight / 2f + topFraction * size);
        }
    }
}
