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
        public float peripheryAlpha = 0.22f;
        public float ringAlpha = 0.4f;
        public float panelDelaySeconds = 0.5f;
        public float shotPanelDelaySeconds = 1.4f;

        public AnimConfig anim = new AnimConfig();
        public ShopConfig shop = new ShopConfig();
        public KitViewConfig kit = new KitViewConfig();
        public PrisonViewConfig prison = new PrisonViewConfig();

        public float frontFaceFraction = 0.22f;
        public float ringDiameter = 1.15f;
        public float cameraSize = 0.55f;

        public float stickKnobFraction = 0.45f;
        public float labelFontFraction = 0.4f;
        public float heartSizeFraction = 0.46f;
        public float heartSpacingFraction = 0.65f;

        public Color background = new Color32(0x1B, 0x22, 0x30, 255);
        public Color floor = new Color32(0x22, 0x2B, 0x3B, 255);
        public Color wall = new Color32(0x56, 0x61, 0x75, 255);
        public Color wallFront = new Color32(0x2D, 0x36, 0x46, 255);
        public Color crate = new Color32(0x8A, 0x5E, 0x36, 255);
        public Color crateFront = new Color32(0x5A, 0x3A, 0x20, 255);
        public Color shadow = new Color32(0x08, 0x0B, 0x11, 255);
        public Color exit = new Color32(0x97, 0xC4, 0x59, 255);

        public Color player = new Color32(0xE8, 0x70, 0x1F, 255);
        public Color cameraLed = new Color32(0xE2, 0x4B, 0x4A, 255);
        public Color hideOutline = new Color32(0xF5, 0xC4, 0xB3, 255);
        public Color dust = new Color32(0x87, 0x87, 0x87, 255);
        public Color gun = new Color32(0xD9, 0xDE, 0xE8, 255);
        public Color taser = new Color32(0xFF, 0xD2, 0x1F, 255);
        public Color shock = new Color32(0xD8, 0xF5, 0xFF, 255);
        public Color bloodStain = new Color32(0x7A, 0x14, 0x18, 255);
        public Color bloodPool = new Color32(0xA3, 0x26, 0x2A, 255);
        public Color shockGlow = new Color(0.31f, 0.67f, 1f, 0.35f);
        public Color gunFlash = new Color32(0xFF, 0xE9, 0xA8, 255);

        // The officer's ring and torch by state; an alert also takes over the zones.
        public Color calm = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color suspicious = new Color32(0xEF, 0x9F, 0x27, 255);
        public Color alert = new Color32(0xE2, 0x4B, 0x4A, 255);
        public Color focusZone = new Color32(0x4C, 0xC9, 0x6B, 255);
        public Color peripheryZone = new Color32(0xF0, 0x8A, 0x24, 255);

        public Color lifeLeft = new Color32(0xE2, 0x4B, 0x4A, 255);
        public Color lifeLost = new Color32(0x46, 0x50, 0x63, 255);

        public Color stickRing = new Color(1f, 1f, 1f, 0.1f);
        public Color stickKnob = new Color(1f, 1f, 1f, 0.3f);
        public Color topBar = new Color32(0x2D, 0x36, 0x46, 255);
        public Color text = new Color32(0xF1, 0xEF, 0xE8, 255);
        public Color panel = new Color(0.106f, 0.133f, 0.188f, 0.94f);
        public Color button = new Color32(0x97, 0xC4, 0x59, 255);
        public Color buttonText = new Color32(0x14, 0x1A, 0x10, 255);

        // A copy whose figures are drawn at the prison's size; the level's own config is never touched.
        public ViewConfig ForPrison()
        {
            ViewConfig copy = JsonUtility.FromJson<ViewConfig>(JsonUtility.ToJson(this));
            copy.anim.badgeDiameter = anim.badgeDiameter * prison.figureHeight / anim.figureHeight;
            copy.anim.figureHeight = prison.figureHeight;
            copy.anim.blobWidth = prison.blobWidth;
            return copy;
        }
    }
}
