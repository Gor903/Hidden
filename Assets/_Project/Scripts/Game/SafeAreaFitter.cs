using UnityEngine;

namespace Hidden.Game
{
    // Keeps its rect inside the device safe area so nothing interactive sits under a cutout or the gesture bar.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rt;
        Rect applied;
        ScreenOrientation appliedOrientation;

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (applied != Screen.safeArea || appliedOrientation != Screen.orientation) Apply();
        }

        void Apply()
        {
            Rect area = Screen.safeArea;
            applied = area;
            appliedOrientation = Screen.orientation;

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 min = area.position;
            Vector2 max = area.position + area.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
