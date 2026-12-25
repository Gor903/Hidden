using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Each cloud is one disc of exactly the rule's size with lighter puffs inside it; they are made with their cloud, so a frame allocates nothing.
    public sealed class SmokeView
    {
        const float GoldenAngle = 137.5f;

        readonly Transform parent;
        readonly Sprite disc;
        readonly Material material;
        readonly KitViewConfig look;
        readonly List<SpriteRenderer[]> drawn = new List<SpriteRenderer[]>();

        public SmokeView(Transform parent, Sprite disc, Material material, KitViewConfig look)
        {
            this.parent = parent;
            this.disc = disc;
            this.material = material;
            this.look = look;
        }

        public void Refresh(IReadOnlyList<SmokeCloud> clouds)
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                if (i == drawn.Count) drawn.Add(Make(i));
                Show(drawn[i], clouds[i]);
            }
        }

        // The first renderer is the whole cloud, the rest are its puffs.
        SpriteRenderer[] Make(int index)
        {
            var made = new SpriteRenderer[1 + look.puffs];
            for (int i = 0; i < made.Length; i++)
                made[i] = ViewUtil.Quad(parent, i == 0 ? "Smoke" + index : "Smoke" + index + "Puff" + i, disc, material, look.smoke, Vector2.zero, Vector2.zero, SortOrder.Smoke);
            return made;
        }

        // Thinner towards its end but never gone before the rule lets eyes through again.
        void Show(SpriteRenderer[] cloud, SmokeCloud smoke)
        {
            float fade = Mathf.Clamp01(smoke.SecondsLeft / look.smokeFadeSeconds);
            float alpha = look.smokeAlpha * Mathf.Lerp(look.smokeThinnest, 1f, fade);
            float grown = Mathf.Clamp01(smoke.Seconds / look.puffSeconds);
            for (int i = 0; i < cloud.Length; i++)
            {
                cloud[i].enabled = smoke.Thick;
                if (!smoke.Thick) continue;
                Color c = i == 0 ? look.smoke : look.puff;
                c.a = i == 0 ? alpha : alpha * look.puffAlpha;
                cloud[i].color = c;
                if (i == 0) Put(cloud[i], smoke.At, 2f * smoke.Radius);
                else PlacePuff(cloud[i], smoke, i, grown);
            }
        }

        void PlacePuff(SpriteRenderer puff, SmokeCloud smoke, int index, float grown)
        {
            float size = smoke.Radius * look.puffSize;
            float angle = index * GoldenAngle + smoke.Seconds * look.puffTurnDegrees;
            float reach = (smoke.Radius - size / 2f) * Mathf.Sqrt((float)index / look.puffs) * grown;
            Put(puff, smoke.At + Vec2.FromDegrees(angle) * reach, size * grown);
        }

        static void Put(SpriteRenderer sprite, Vec2 at, float diameter)
        {
            sprite.transform.localPosition = new Vector3(at.X, at.Y, 0f);
            sprite.transform.localScale = new Vector3(diameter, diameter, 1f);
        }
    }
}
