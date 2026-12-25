using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    public enum CameraMood { Calm, Suspicious, Alarmed, Off }

    // The wall camera: a body turned along its cone, a blinking LED whose rhythm tells the mood, and the same badge the officers get.
    public sealed class CameraView
    {
        const float BodyUnits = 22f;
        const float LedX = 6f;
        const float LedY = 2f;
        const float TurnToFacing = 90f;
        const float Half = 0.5f;
        const float BadgeSpriteUnits = 16f;

        readonly Transform root;
        readonly Transform body;
        readonly SpriteRenderer bodyRenderer;
        readonly SpriteRenderer led;
        readonly SpriteRenderer badge;
        readonly Transform badgeTransform;
        readonly FigureArtSet set;
        readonly ViewConfig view;
        readonly AnimConfig anim;
        readonly BadgeState badgeState;
        float seconds;
        BadgeKind shownBadge = (BadgeKind)(-1);

        CameraView(Transform parent, string name, FigureArtSet set, Sprite disc, Material material, ViewConfig view)
        {
            this.set = set;
            this.view = view;
            anim = view.anim;
            badgeState = new BadgeState(anim);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            root = go.transform;

            float scale = view.cameraSize / BodyUnits;
            bodyRenderer = ViewUtil.Quad(root, "Body", set.cameraBody, material, Color.white, Vector2.zero,
                new Vector2(scale, scale), SortOrder.Camera);
            body = bodyRenderer.transform;
            led = ViewUtil.Quad(body, "Led", disc, material, view.cameraLed, new Vector2(LedX, LedY),
                new Vector2(anim.ledDiameter / scale, anim.ledDiameter / scale), SortOrder.CameraLed);
            badge = ViewUtil.Quad(root, "Badge", set.badgeQuestion, material, Color.white, new Vector2(0f, anim.cameraBadgeOffset),
                Vector2.zero, SortOrder.Badge);
            badgeTransform = badge.transform;
            badge.enabled = false;
        }

        public static CameraView Create(Transform parent, string name, FigureArtSet set, Sprite disc, Material material, ViewConfig view) =>
            new CameraView(parent, name, set, disc, material, view);

        public void Refresh(Vec2 position, float facingDegrees, CameraMood mood, float dt)
        {
            seconds += dt;
            root.localPosition = new Vector3(position.X, position.Y, 0f);
            body.localRotation = Quaternion.Euler(0f, 0f, facingDegrees + TurnToFacing);

            float period = mood == CameraMood.Alarmed ? anim.ledAlarmSeconds : mood == CameraMood.Suspicious ? anim.ledSuspiciousSeconds : anim.ledCalmSeconds;
            bool off = mood == CameraMood.Off;
            Color color = off ? view.kit.cameraOffLed : mood == CameraMood.Suspicious ? view.suspicious : view.cameraLed;
            bool on = off || seconds % period < period * Half;
            bodyRenderer.color = off ? view.kit.cameraOff : Color.white;
            float level = on ? 1f : anim.ledOffBrightness;
            led.color = new Color(color.r * level, color.g * level, color.b * level, 1f);

            badgeState.Tick(mood == CameraMood.Alarmed ? BadgeKind.Alert : mood == CameraMood.Suspicious ? BadgeKind.Question : BadgeKind.None, dt);
            if (badgeState.Kind != shownBadge)
            {
                shownBadge = badgeState.Kind;
                if (shownBadge != BadgeKind.None) badge.sprite = shownBadge == BadgeKind.Alert ? set.badgeAlert : set.badgeQuestion;
            }
            float size = anim.badgeDiameter * badgeState.Scale / BadgeSpriteUnits;
            badge.enabled = badgeState.Kind != BadgeKind.None && size > 0f;
            badgeTransform.localScale = new Vector3(size, size, 1f);
        }
    }
}
