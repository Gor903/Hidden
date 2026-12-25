using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The rings a loud thing sends over the floor; made up front, so showing them allocates nothing.
    public sealed class NoiseRings
    {
        // The ring's art is this many units wide.
        const float RingUnits = 32f;
        const int Rings = 3;

        readonly SpriteRenderer[] rings = new SpriteRenderer[Rings];
        readonly KitViewConfig look;
        readonly Color colour;
        readonly float width;

        public NoiseRings(Transform parent, string name, Sprite ring, Material material, KitViewConfig look, Color colour, float width)
        {
            this.look = look;
            this.colour = colour;
            this.width = width;
            for (int i = 0; i < rings.Length; i++)
                rings[i] = ViewUtil.Quad(parent, name + "Ring" + i, ring, material, colour, Vector2.zero, Vector2.zero, SortOrder.Shot - 1);
            Hide();
        }

        public void Hide()
        {
            for (int i = 0; i < rings.Length; i++) rings[i].enabled = false;
        }

        public void Show(Vec2 at, float seconds)
        {
            float left = Mathf.Clamp01(1f - seconds / look.crashSeconds);
            float spread = Mathf.Clamp01(seconds / look.shardFlySeconds);
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i].enabled = left > 0f;
                Color c = colour;
                c.a = (look.ringAlpha - look.ringFade * i) * left;
                rings[i].color = c;
                float size = width * (1f + look.ringGrow * i) * spread / RingUnits;
                rings[i].transform.localScale = new Vector3(size, size * look.squash, 1f);
                rings[i].transform.localPosition = new Vector3(at.X, at.Y, 0f);
            }
        }
    }
}
