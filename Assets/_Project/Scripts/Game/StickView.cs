using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The ring and knob under the thumb; sizes and positions come from the Core stick, in canvas units.
    public sealed class StickView : MonoBehaviour
    {
        [SerializeField] Canvas canvas;
        [SerializeField] HiddenConfig config;
        [SerializeField] RectTransform ring;
        [SerializeField] RectTransform knob;

        public void Refresh(FloatingStick stick, int screenWidth)
        {
            bool active = stick.Active;
            if (ring.gameObject.activeSelf != active)
            {
                ring.gameObject.SetActive(active);
                knob.gameObject.SetActive(active);
            }
            if (!active) return;

            float scale = canvas.scaleFactor;
            float radius = screenWidth * config.stealth.stick.radiusScreenWidth;
            ring.anchoredPosition = new Vector2(stick.Origin.X, stick.Origin.Y) / scale;
            ring.sizeDelta = Vector2.one * (2f * radius / scale);
            knob.anchoredPosition = new Vector2(stick.Origin.X + stick.Value.X * radius, stick.Origin.Y + stick.Value.Y * radius) / scale;
            knob.sizeDelta = ring.sizeDelta * config.view.stickKnobFraction;
        }
    }
}
