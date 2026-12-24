using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;
using Pose = Hidden.Core.Pose;

namespace Hidden.Tests.Game
{
    public class ConeMeshTests
    {
        static readonly string[] Room =
        {
            "########",
            "#......#",
            "#......#",
            "#P.....#",
            "########",
        };

        Mesh mesh;

        [SetUp]
        public void SetUp() => mesh = new Mesh();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(mesh);

        // Vision.Outline runs right edge to left, so the buffer is a counter-clockwise fan until ConeMesh flips it.
        static Vec2[] Outline(int rays, float facing, float halfAngle = 25f, float range = 4f)
        {
            var buffer = new Vec2[rays + 1];
            Vision.Outline(GridMap.Parse(Room), new Pose(new Vec2(1.5f, 2.5f), facing), new ViewCone(halfAngle, range), buffer);
            return buffer;
        }

        [Test]
        public void Fill_MakesOneVertexPerOutlinePointAndAFanOfTriangles()
        {
            Vec2[] outline = Outline(8, 0f);

            ConeMesh.Fill(mesh, outline);

            Assert.AreEqual(outline.Length, mesh.vertexCount);
            Assert.AreEqual((outline.Length - 2) * 3, mesh.triangles.Length);
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(-135f)]
        public void Fill_WindsEveryTriangleClockwise_SoBackFaceCullingKeepsIt(float facing)
        {
            ConeMesh.Fill(mesh, Outline(12, facing));

            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                Assert.Less(cross, 0f, "triangle " + i / 3 + " is not clockwise seen from the camera");
            }
        }

        [Test]
        public void Fill_WiderThanHalfATurn_StillWindsEveryTriangleClockwise()
        {
            ConeMesh.Fill(mesh, Outline(24, 0f, 120f, 1f));

            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                Assert.Less(cross, 0f, "triangle " + i / 3 + " is not clockwise seen from the camera");
            }
        }

        [Test]
        public void Fill_PutsVerticesWhereTheOutlineIs()
        {
            Vec2[] outline = Outline(6, 0f);

            ConeMesh.Fill(mesh, outline);

            Vector3[] v = mesh.vertices;
            for (int i = 0; i < outline.Length; i++)
            {
                Assert.AreEqual(outline[i].X, v[i].x, 1e-5f, "x of point " + i);
                Assert.AreEqual(outline[i].Y, v[i].y, 1e-5f, "y of point " + i);
            }
        }

        [Test]
        public void Fill_AgainWithAShorterOutline_ReplacesTheOldShape()
        {
            ConeMesh.Fill(mesh, Outline(20, 0f));
            Vec2[] shorter = Outline(5, 0f);

            ConeMesh.Fill(mesh, shorter);

            Assert.AreEqual(shorter.Length, mesh.vertexCount);
            Assert.AreEqual((shorter.Length - 2) * 3, mesh.triangles.Length);
        }

        [Test]
        public void Fill_KeepsTheBoundsAroundTheCone()
        {
            Vec2[] outline = Outline(6, 0f);

            ConeMesh.Fill(mesh, outline);

            foreach (Vec2 p in outline) Assert.IsTrue(mesh.bounds.Contains(new Vector3(p.X, p.Y, 0f)), p.ToString());
        }
    }
}
