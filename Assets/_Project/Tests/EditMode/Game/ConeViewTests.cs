using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Pose = Hidden.Core.Pose;

namespace Hidden.Tests.Game
{
    public class ConeViewTests
    {
        static readonly string[] Room = { "#####", "#P..#", "#####" };

        [Test]
        public void Draw_TintsThroughAPropertyTheConeShaderReads()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.ConeMaterialPath);
            var go = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                var cone = go.AddComponent<ConeView>();
                cone.Setup(GridMap.Parse(Room), new ViewCone(25f, 4f), 8, material, 0);
                var color = new Color(1f, 0.5f, 0.25f, 0.3f);

                cone.Draw(new Pose(new Vec2(1.5f, 1.5f), 0f), color);

                var block = new MaterialPropertyBlock();
                go.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                Assert.IsTrue(material.HasColor(ConeView.TintProperty), "the shader has no such property");
                Color drawn = block.GetColor(ConeView.TintProperty);
                Assert.AreEqual(color.r, drawn.r, 0.01f);
                Assert.AreEqual(color.g, drawn.g, 0.01f);
                Assert.AreEqual(color.b, drawn.b, 0.01f);
                Assert.AreEqual(color.a, drawn.a, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
