using Hidden.Core;
using UnityEngine;
using Pose = Hidden.Core.Pose;

namespace Hidden.Game
{
    // Draws a view cone with the same raycast the detection rule uses, so the picture cannot disagree with it.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ConeView : MonoBehaviour
    {
        // The 2D mesh shader ignores vertex colours; this tint is the only colour it reads.
        public const string TintProperty = "_White";
        static readonly int Tint = Shader.PropertyToID(TintProperty);

        GridMap map;
        Smoke smoke;
        ViewCone cone;
        float turn;
        Vec2[] outline;
        Mesh mesh;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;

        public void Setup(GridMap map, ViewCone cone, int rays, Material material, int order, float turn = 0f, Smoke smoke = null)
        {
            this.map = map;
            this.cone = cone;
            this.turn = turn;
            this.smoke = smoke;
            outline = new Vec2[rays + 1];
            mesh = new Mesh { name = "Cone" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            block = new MaterialPropertyBlock();
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingOrder = order;
        }

        public void Draw(Pose pose, Color color)
        {
            meshRenderer.enabled = true;
            Vision.Outline(map, new Pose(pose.Position, Angles.Wrap(pose.Facing + turn)), cone, outline, smoke);
            ConeMesh.Fill(mesh, outline);
            block.SetColor(Tint, color);
            meshRenderer.SetPropertyBlock(block);
        }

        public void Hide() => meshRenderer.enabled = false;

        void OnDestroy()
        {
            if (mesh != null) ViewUtil.Discard(mesh);
        }
    }
}
