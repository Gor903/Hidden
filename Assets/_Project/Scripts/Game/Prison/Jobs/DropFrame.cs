using UnityEngine;

namespace Hidden.Game
{
    // The dashed box round the one place a held piece would drop into, and nowhere else.
    public sealed class DropFrame
    {
        public const int None = -1;

        public DashedFrameGraphic Graphic { get; }
        public int Target { get; private set; } = None;

        public DropFrame(Transform parent, Color color)
        {
            Graphic = ShopUi.Node(parent, "Frame").gameObject.AddComponent<DashedFrameGraphic>();
            Graphic.color = color;
            Graphic.raycastTarget = false;
            Graphic.gameObject.SetActive(false);
        }

        // For a new screen size, which also takes the frame away.
        public void Style(float unit)
        {
            Graphic.Style(JobLayout.FrameRadius * unit, JobLayout.FrameStroke * unit, JobLayout.FrameDash * unit, JobLayout.FrameGap * unit);
            Hide();
        }

        public void Show(int target, Box box)
        {
            if (target == Target) return;
            Target = target;
            ShopUi.Place(Graphic.rectTransform, box);
            Graphic.gameObject.SetActive(true);
        }

        public void Hide()
        {
            Target = None;
            Graphic.gameObject.SetActive(false);
        }
    }
}
