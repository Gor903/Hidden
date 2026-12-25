using System;
using UnityEngine;

namespace Hidden.Game
{
    // Look of the escape items; sizes are in cells unless the name says otherwise.
    [Serializable]
    public class KitViewConfig
    {
        // A drag this share of the screen's width from the button's centre is a full throw.
        public float fullDragScreenWidth = 0.37f;
        public float hintSeconds = 2.5f;

        public float handHeight = 0.6f;
        public float risePerCell = 0.37f;
        public float spinDegreesPerSecond = 540f;
        public float bottleLength = 0.5f;
        public int aimDots = 20;
        public float dotDiameter = 0.1f;
        public float markWidth = 0.8f;
        public float squash = 0.7f;

        public float crashSeconds = 1.2f;
        public float ringWidth = 1.42f;
        public float ringGrow = 0.7f;
        public float ringAlpha = 0.9f;
        public float ringFade = 0.28f;
        public int shards = 6;
        public float shardLength = 0.16f;
        public float shardSpread = 0.45f;
        public float shardFlySeconds = 0.2f;
        public float crashRise = 0.95f;

        public float pieX = 0.61f;
        public float pieY = 1.13f;
        public float pieDisc = 0.27f;
        public float pieWedge = 0.215f;
        public int pieSteps = 40;
        public float cameraPieY = 0.65f;

        public float smokeAlpha = 0.72f;
        public float smokeThinnest = 0.45f;
        public float smokeFadeSeconds = 0.8f;
        public int puffs = 9;
        public float puffSize = 0.8f;
        public float puffAlpha = 0.5f;
        public float puffSeconds = 0.25f;
        public float puffTurnDegrees = 14f;

        public float shotNoiseWidth = 2.5f;

        public float gainSeconds = 1.2f;
        public float billOutShare = 0.25f;
        public float billInShare = 0.3f;
        public float billSide = 1.15f;
        public float billRise = 0.25f;
        public float chipRise = 1.15f;
        public float billMargin = 0.7f;
        public float billWidth = 0.93f;
        public float billTilt = 14f;
        public float envelopeWidth = 0.76f;
        public float envelopeTilt = 8f;

        public Color frozen = new Color32(0x5C, 0xCB, 0xF5, 255);
        public Color held = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color down = new Color32(0x56, 0x61, 0x75, 255);
        public Color smoke = new Color32(0x9A, 0xA5, 0xB8, 255);
        public Color puff = new Color32(0xC9, 0xCE, 0xD8, 255);
        public Color shotNoise = new Color32(0xE2, 0x4B, 0x4A, 255);
        public Color cameraOff = new Color32(0x7B, 0x87, 0x9C, 255);
        public Color cameraOffLed = new Color32(0x4A, 0x51, 0x63, 255);
        public Color aim = new Color32(0xF1, 0xEF, 0xE8, 255);
        public Color noise = new Color32(0x8F, 0xD9, 0xB2, 255);
        public Color shard = new Color32(0x7F, 0xD3, 0xA6, 255);
        public Color money = new Color32(0x8F, 0xE3, 0x88, 255);
        public Color button = new Color32(0x2D, 0x36, 0x46, 255);
        public Color buttonRim = new Color32(0x56, 0x61, 0x75, 255);
        public Color cancel = new Color32(0xE2, 0x4B, 0x4A, 255);
        public Color moon = new Color32(0xFF, 0xD9, 0x8A, 255);
        public Color stage = new Color32(0x26, 0x33, 0x4D, 255);
        public Color grass = new Color32(0x2B, 0x3B, 0x33, 255);
        public Color gate = new Color32(0x56, 0x61, 0x75, 255);
        public Color gateOpen = new Color32(0x97, 0xC4, 0x59, 255);
        public float unlitAlpha = 0.35f;
    }
}
