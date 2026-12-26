using System;
using UnityEngine;

namespace Hidden.Game
{
    // How the prison home looks; lengths are in cells, speeds in the concept's pixels per second, and the rest of the look is the level's own.
    [Serializable]
    public class PrisonViewConfig
    {
        public float figureHeight = 1.92f;
        public float blobWidth = 0.72f;
        public float ringDiameter = 1.1f;
        public float beltSpeed = 900f;
        public float dimAlpha = 0.72f;
        public float ownRingAlpha = 0.6f;
        // The neighbours start their breathing this many seconds apart, so they do not rise and fall together.
        public float breathStaggerSeconds = 0.37f;
        // How small a spot gets before it is gone, as a share of its size.
        public float smallestSpot = 0.45f;
        // How faint a number plate is once it is stamped.
        public float stampedAlpha = 0.45f;

        public Color corridor = new Color32(0x1F, 0x27, 0x35, 255);
        public Color bars = new Color32(0x3A, 0x43, 0x54, 255);
        public Color ownCell = new Color32(0x2C, 0x3A, 0x34, 255);
        public Color tag = new Color32(0x10, 0x14, 0x1D, 255);
        public Color dim = new Color32(0x10, 0x14, 0x1D, 255);
        public Color laundryWall = new Color32(0x46, 0x50, 0x65, 255);
        public Color beltTop = new Color32(0x8D, 0x96, 0xA8, 255);
        public Color barFill = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color bookcase = new Color32(0x8A, 0x5E, 0x36, 255);
        public Color dishWater = new Color32(0x4F, 0x8F, 0xB8, 255);
        public Color giftBlanket = new Color32(0x5D, 0x7A, 0x99, 255);
        public Color speaker = new Color32(0x6B, 0x4A, 0x1F, 255);
        public Color loss = new Color32(0xFF, 0x8E, 0x8A, 255);
        public Color liarWall = new Color32(0x3B, 0x34, 0x46, 255);
        public Color liarFloor = new Color32(0x24, 0x1F, 0x2E, 255);
        // How faint the cards of the gifts already taken are.
        public float giftDimAlpha = 0.55f;
        // After taking, OK ignores presses for this long, so a double tap cannot take and close in one go.
        public float giftOkSeconds = 0.6f;
        // A double tap on the button before it would close the result unread.
        public float outcomeOkSeconds = 0.6f;
    }
}
