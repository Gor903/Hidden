using System;

namespace Hidden.Game
{
    // Look-and-motion tunables of the cutout figures; lengths in cells unless noted, angles in degrees, times in seconds.
    [Serializable]
    public class AnimConfig
    {
        public float figureHeight = 1.2f;
        public float depthSwing = 0.5f;
        public float minLimbScale = 0.35f;
        public float facingHysteresis = 10f;
        public float poseBlendSeconds = 0.12f;

        public float movingSpeed = 0.2f;
        public float turningDegreesPerSecond = 30f;
        public float turnDegreesPerCycle = 180f;

        public float breathSeconds = 2.5f;
        public float breathUnits = 0.8f;
        public float lookSeconds = 4f;
        public float lookHoldSeconds = 0.6f;

        public float torchArmDegrees = 62f;
        public float torchFollow = 0.6f;

        public float startleSeconds = 0.3f;
        public float startleHopUnits = 8f;
        public float startleLeanDegrees = 12f;
        public float cheerSeconds = 0.5f;
        public float cheerHopUnits = 6f;
        public float cheerArmDegrees = 15f;

        public float downSeconds = 0.35f;
        public float fallenRollDegrees = 82f;
        public float fallenArmSpread = 35f;
        public float flashSeconds = 0.1f;
        public float flashDiameter = 0.35f;
        public float tracerSeconds = 0.15f;
        public float tracerWidth = 0.06f;

        public float shakeHertz = 9f;
        public float shakeDegrees = 10f;
        public float shakeUnits = 1.2f;

        public float boltSeconds = 0.35f;
        public float boltStepSeconds = 0.05f;
        public int boltSegments = 9;
        public float boltJag = 0.2f;
        public float boltWidth = 0.045f;

        public int arcCount = 6;
        public int arcSegments = 4;
        public float arcStepSeconds = 0.08f;
        public float arcWidth = 0.022f;
        public float arcStepUnits = 14f;
        public float arcMiddleUnits = 39f;
        public float arcReachX = 20f;
        public float arcReachY = 34f;
        public float glowWidthScale = 2.4f;

        public float stainSeconds = 0.3f;
        public float stainUnits = 5f;
        public float poolSeconds = 0.8f;
        public float poolWidth = 1f;

        public float armInSeconds = 0.08f;
        public float armHoldSeconds = 0.5f;
        public float armOutSeconds = 0.2f;
        public float throwSeconds = 0.15f;
        public float armBackDegrees = 195f;
        public float armThrownDegrees = 60f;
        public float armAwayDegrees = 125f;
        public float armTowardDegrees = 55f;
        public float armPressDegrees = 110f;

        public float hideFadeSeconds = 0.25f;
        public float hiddenBrightness = 0.45f;
        public float hideOutlineAlpha = 0.9f;

        public float dustShare = 0.6f;
        public float dustAlpha = 0.5f;
        public float dustDriftUnits = 6f;

        public float badgeDiameter = 0.36f;
        public float badgePopSeconds = 0.2f;
        public float badgePeakAt = 0.7f;
        public float badgeOvershoot = 0.25f;
        public float badgeHoldSeconds = 0.4f;
        public float cameraBadgeOffset = 0.5f;

        public float ringSquash = 0.55f;
        public float blobWidth = 0.5f;
        public float blobAlpha = 0.4f;
        public float playerRingAlpha = 0.35f;

        public float ledDiameter = 0.16f;
        public float ledCalmSeconds = 1.6f;
        public float ledSuspiciousSeconds = 0.6f;
        public float ledAlarmSeconds = 0.2f;
        public float ledOffBrightness = 0.4f;
    }
}
