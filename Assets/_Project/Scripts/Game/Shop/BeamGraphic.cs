using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A lamp's cone of light: as wide as its rect at the bottom and narrower at the top.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BeamGraphic : MaskableGraphic
    {
        float topShare = 1f;

        public float TopShare
        {
            set
            {
                topShare = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            Rect r = rectTransform.rect;
            float inset = r.width * (1f - topShare) / 2f;
            mesh.Clear();
            mesh.AddVert(new Vector3(r.xMin, r.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin + inset, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax - inset, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMin), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
