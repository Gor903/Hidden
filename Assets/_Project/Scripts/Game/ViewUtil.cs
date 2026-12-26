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
    // Back to front; cones sit under walls so a cone edge never paints over a wall face, and the periphery sits under the focus.
    static class SortOrder
    {
        public const int Floor = 0;
        public const int Shadow = 1;
        public const int Periphery = 2;
        public const int Cone = 3;
        public const int Exit = 3;
        public const int WallTop = 4;
        public const int WallFront = 5;
        public const int Ring = 6;
        public const int Blob = 7;
        public const int Pool = 8;
        public const int Envelope = 8;
        public const int Dust = 8;
        public const int Camera = 9;
        public const int CameraLed = 10;
        public const int Figure = 11;
        // Over every figure, which still shows through it.
        public const int Smoke = 3900;
        public const int Shot = 4000;
        // Over the shots and under the badges, so a request is never hidden by a figure.
        public const int Letter = 4500;
        // The picture on a request bubble.
        public const int LetterIcon = 4501;
        public const int Badge = 5000;

        // A hundredth of a cell is finer than any figure moves between two frames, and it keeps every figure below the badges.
        const float StepsPerCell = 100f;

        // Lower on the map is nearer the viewer, so it draws over what stands above it.
        public static int FigureAt(float y, float mapHeight) => Figure + Mathf.RoundToInt((mapHeight - y) * StepsPerCell);
    }
}
