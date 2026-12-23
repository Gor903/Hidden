using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Fills a mesh with a triangle fan from a Vision outline; the buffers are shared so a frame allocates nothing once they have grown.
    public static class ConeMesh
    {
        static readonly List<Vector3> Vertices = new List<Vector3>();
        static readonly List<int> Triangles = new List<int>();

        // The outline runs right to left, which is counter-clockwise; the cone material culls back faces, so each triangle is flipped to clockwise.
        public static void Fill(Mesh mesh, Vec2[] outline)
        {
            Vertices.Clear();
            Triangles.Clear();

            for (int i = 0; i < outline.Length; i++)
                Vertices.Add(new Vector3(outline[i].X, outline[i].Y, 0f));
            for (int i = 1; i < outline.Length - 1; i++)
            {
                Triangles.Add(0);
                Triangles.Add(i + 1);
                Triangles.Add(i);
            }

            mesh.Clear();
            mesh.SetVertices(Vertices);
            mesh.SetTriangles(Triangles, 0);
        }
    }
}
