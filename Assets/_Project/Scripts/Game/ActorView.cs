using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // A disc or square body with a small nose showing where it faces, and an optional state ring underneath.
    public sealed class ActorView : MonoBehaviour
    {
        SpriteRenderer body;
        SpriteRenderer nose;
        SpriteRenderer ring;
        Color bodyColor;
        Color noseColor;
        float dimmedAlpha;
        bool dimmed;

        public static ActorView Create(Transform parent, string name, Sprite bodySprite, Sprite disc, Material material,
            Color bodyColor, Color noseColor, float size, ViewConfig view, float ringSize, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var actor = go.AddComponent<ActorView>();
            actor.bodyColor = bodyColor;
            actor.noseColor = noseColor;
            actor.dimmedAlpha = view.hiddenAlpha;
            actor.body = ViewUtil.Quad(go.transform, "Body", bodySprite, material, bodyColor, Vector2.zero, new Vector2(size, size), order);
            actor.nose = ViewUtil.Quad(go.transform, "Nose", disc, material, noseColor, new Vector2(view.noseOffset, 0f),
                new Vector2(view.noseDiameter, view.noseDiameter), order + 1);
            if (ringSize > 0f)
                actor.ring = ViewUtil.Quad(go.transform, "Ring", disc, material, Color.clear, Vector2.zero,
                    new Vector2(ringSize, ringSize), SortOrder.Ring);
            return actor;
        }

        public void Place(Vec2 position, float facingDegrees)
        {
            transform.localPosition = new Vector3(position.X, position.Y, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, facingDegrees);
            // The ring is a disc under the body: turning with the actor changes nothing it shows.
        }

        public void SetRing(Color color)
        {
            if (ring != null) ring.color = color;
        }

        public void SetDimmed(bool value)
        {
            if (value == dimmed) return;
            dimmed = value;
            body.color = With(bodyColor, value ? dimmedAlpha : bodyColor.a);
            nose.color = With(noseColor, value ? dimmedAlpha : noseColor.a);
        }

        static Color With(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
    }
}
