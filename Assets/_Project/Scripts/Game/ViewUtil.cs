using UnityEngine;

namespace Hidden.Game
{
    static class ViewUtil
    {
        // Destroy is refused in edit mode, where the frame capture builds the same views.
        public static void Discard(Object target)
        {
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }

        public static void DiscardChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Discard(parent.GetChild(i).gameObject);
        }

        public static SpriteRenderer Quad(Transform parent, string name, Sprite sprite, Material material, Color color,
            Vector2 center, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}

namespace Hidden.Game
{
    // Back to front; cones sit under walls so a cone edge never paints over a wall face.
    static class SortOrder
    {
        public const int Floor = 0;
        public const int Shadow = 1;
        public const int Cone = 2;
        public const int Exit = 2;
        public const int WallTop = 3;
        public const int WallFront = 4;
        public const int Ring = 5;
        public const int Body = 6;
        public const int Nose = 7;
        public const int Player = 8;
    }
}
