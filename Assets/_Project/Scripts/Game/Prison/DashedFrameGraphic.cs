using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A dashed line round a rounded box as big as its rect, in its colour; the dashes are rebuilt only when the rect changes size.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DashedFrameGraphic : MaskableGraphic
    {
        float radius;
        float stroke;
        float dash;
        float gap;
        DashedFrame shape;
        Vector2 shapeSize;

        // The line's size in canvas units; the radius is of the middle of the line.
        public void Style(float radius, float stroke, float dash, float gap)
        {
            this.radius = radius;
            this.stroke = stroke;
            this.dash = dash;
            this.gap = gap;
            shape = null;
            SetVerticesDirty();
        }

        // Null until the rect is big enough to hold the corners.
        public DashedFrame Shape
        {
            get
            {
                Vector2 size = rectTransform.rect.size;
                bool fits = stroke > 0f && size.x >= 2f * radius + stroke && size.y >= 2f * radius + stroke;
                if (!fits) return null;
                if (shape == null || size != shapeSize)
                {
                    shape = new DashedFrame(size.x, size.y, radius, stroke, dash, gap);
                    shapeSize = size;
                }
                return shape;
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            DashedFrame frame = Shape;
            if (frame == null) return;
            Vector2 middle = rectTransform.rect.center;
            foreach (Hidden.Core.Vec2 p in frame.Points) mesh.AddVert(new Vector3(middle.x + p.X, middle.y + p.Y), color, Vector2.zero);
            for (int i = 0; i < frame.Triangles.Length; i += 3) mesh.AddTriangle(frame.Triangles[i], frame.Triangles[i + 1], frame.Triangles[i + 2]);
        }
    }
}
