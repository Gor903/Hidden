using System;
using UnityEngine;

namespace Hidden.Game
{
    // The shop's own look; every other colour on the screen is the level's.
    [Serializable]
    public class ShopConfig
    {
        public float messageSeconds = 2.5f;
        public Color muted = new Color32(0xC3, 0xC9, 0xD4, 255);
        public Color price = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color stageWall = new Color32(0x46, 0x50, 0x65, 255);
        public Color stageFloor = new Color32(0x22, 0x2B, 0x3B, 255);
        // Fainter than in the design picture, because the game blends light in linear colour.
        public Color beam = new Color(1f, 0.961f, 0.69f, 0.039f);
        public Color spot = new Color(0.765f, 0.424f, 0.01f, 0.384f);
        public Color footShadow = new Color32(0x14, 0x1A, 0x26, 255);
        public Color billDark = new Color32(0x24, 0x80, 0x3F, 255);
        public Color billLight = new Color32(0x2F, 0x9E, 0x4F, 255);
        public Color billBand = new Color(0.937f, 0.902f, 0.812f, 0.9f);
    }
}
