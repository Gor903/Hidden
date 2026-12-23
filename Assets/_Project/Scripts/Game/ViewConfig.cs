using System;
using UnityEngine;

namespace Hidden.Game
{
    // Look and layout tunables; sizes are in cells, fractions are of the screen, colours follow the Night palette.
    [Serializable]
    public class ViewConfig
    {
        public float topBarFraction = 0.08f;
        public int raysPerCone = 48;
        public float coneAlpha = 0.3f;
        public float ringAlpha = 0.6f;
        public float panelDelaySeconds = 0.5f;

        public float frontFaceFraction = 0.22f;
        public float playerDiameter = 0.6f;
        public float officerDiameter = 0.7f;
        public float ringDiameter = 1.15f;
        public float cameraSize = 0.55f;
        public float noseDiameter = 0.22f;
        public float noseOffset = 0.2f;
        public float hiddenAlpha = 0.35f;

        public float stickKnobFraction = 0.45f;
        public float labelFontFraction = 0.4f;

        public Color background = new Color32(0x1B, 0x22, 0x30, 255);
        public Color floor = new Color32(0x22, 0x2B, 0x3B, 255);
        public Color wall = new Color32(0x56, 0x61, 0x75, 255);
        public Color wallFront = new Color32(0x2D, 0x36, 0x46, 255);
        public Color crate = new Color32(0x8A, 0x5E, 0x36, 255);
        public Color crateFront = new Color32(0x5A, 0x3A, 0x20, 255);
        public Color shadow = new Color32(0x08, 0x0B, 0x11, 255);
        public Color exit = new Color32(0x97, 0xC4, 0x59, 255);

        public Color player = new Color32(0xE8, 0x70, 0x1F, 255);
        public Color playerNose = new Color32(0xF4, 0xB0, 0x78, 255);
        public Color officer = new Color32(0x26, 0x38, 0x5E, 255);
        public Color officerNose = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color cameraBody = new Color32(0xC9, 0xCD, 0xD6, 255);
        public Color cameraLed = new Color32(0xE2, 0x4B, 0x4A, 255);

        // Officer cone and ring colours by state; the camera has its own calm colour.
        public Color calm = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color suspicious = new Color32(0xEF, 0x9F, 0x27, 255);
        public Color alert = new Color32(0xE2, 0x4B, 0x4A, 255);
        public Color cameraCone = new Color32(0xAF, 0xA9, 0xEC, 255);

        public Color stickRing = new Color(1f, 1f, 1f, 0.1f);
        public Color stickKnob = new Color(1f, 1f, 1f, 0.3f);
        public Color topBar = new Color32(0x2D, 0x36, 0x46, 255);
        public Color text = new Color32(0xF1, 0xEF, 0xE8, 255);
        public Color panel = new Color(0.106f, 0.133f, 0.188f, 0.94f);
        public Color button = new Color32(0x97, 0xC4, 0x59, 255);
        public Color buttonText = new Color32(0x14, 0x1A, 0x10, 255);
    }
}
