using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The dark disc and the wedge over a stopped guard or a camera that is off; the mesh is refilled in place, so a frame allocates nothing.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PieView : MonoBehaviour
    {
        static readonly int Tint = Shader.PropertyToID(ConeView.TintProperty);

        KitViewConfig look;
        Vector2 offset;
        MaterialPropertyBlock block;
        SpriteRenderer back;
        Mesh mesh;
        MeshRenderer wedge;
        Vec2[] outline;

        public bool Shown => wedge.enabled;

        public static PieView Create(Transform parent, string name, Sprite disc, Material sprites, Material meshes, ViewConfig view, Vector2 offset)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            var pie = go.AddComponent<PieView>();
            pie.offset = offset;
            pie.Setup(disc, sprites, meshes, view);
            return pie;
        }

        void Setup(Sprite disc, Material sprites, Material meshes, ViewConfig view)
        {
            look = view.kit;
            outline = new Vec2[look.pieSteps + 2];
            back = ViewUtil.Quad(transform, "Disc", disc, sprites, view.background, Vector2.zero, Vector2.one * (2f * look.pieDisc), SortOrder.Badge);
            mesh = new Mesh { name = "Pie" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            wedge = GetComponent<MeshRenderer>();
            wedge.sharedMaterial = meshes;
            wedge.sortingOrder = SortOrder.Badge + 1;
            block = new MaterialPropertyBlock();
            Show(Vec2.Zero, 0f, look.frozen);
        }

        // Nothing is drawn once the share is used up.
        public void Show(Vec2 over, float share, Color colour)
        {
            bool on = share > 0f;
            back.enabled = on;
            wedge.enabled = on;
            if (!on) return;
            transform.localPosition = new Vector3(over.X + offset.x, over.Y + offset.y, 0f);
            block.SetColor(Tint, colour);
            wedge.SetPropertyBlock(block);
            PieShape.Outline(Vec2.Zero, look.pieWedge, share, outline);
            ConeMesh.Fill(mesh, outline);
        }

        void OnDestroy()
        {
            if (mesh != null) ViewUtil.Discard(mesh);
        }
    }
}
