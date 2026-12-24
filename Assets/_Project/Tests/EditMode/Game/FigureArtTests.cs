using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class FigureArtTests
    {
        const float PivotEps = 0.01f;

        static FigureArtSet Load()
        {
            var set = AssetDatabase.LoadAssetAtPath<FigureArtSet>(FigureArtBuilder.SetPath);
            Assert.IsNotNull(set, "No art set at " + FigureArtBuilder.SetPath + "; run tools/bootstrap.sh setup.");
            return set;
        }

        static IEnumerable<(string Name, Sprite Sprite)> Sprites(object target, string path)
        {
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = field.GetValue(target);
                if (field.FieldType == typeof(Sprite)) yield return (path + field.Name, (Sprite)value);
                else if (value != null && field.FieldType.IsDefined(typeof(System.SerializableAttribute), false))
                    foreach (var inner in Sprites(value, path + field.Name + ".")) yield return inner;
            }
        }

        [Test]
        public void ArtSet_EverySpriteIsSet()
        {
            var all = Sprites(Load(), string.Empty).ToList();

            Assert.AreEqual(2 * typeof(CharacterArt).GetFields().Length + 5, all.Count);
            foreach (var (name, sprite) in all) Assert.IsNotNull(sprite, name + " is not set");
        }

        [Test]
        public void AllSprites_ShareOneTexture()
        {
            Texture2D[] textures = Sprites(Load(), string.Empty).Select(s => s.Sprite.texture).Distinct().ToArray();

            Assert.AreEqual(1, textures.Length, "figures on two textures cost a draw call each");
            Assert.AreEqual(FigureArtBuilder.AtlasSize, textures[0].width);
        }

        [Test]
        public void Pivots_SitOnTheJoint()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(FigureArtBuilder.TexturePath).OfType<Sprite>().ToDictionary(s => s.name);

            foreach (PartArt part in FigureShapes.All())
            {
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Sprite sprite = sprites[part.Name];
                float perUnit = FigureRaster.PixelsPerUnit;
                Assert.AreEqual(-x0 * perUnit, sprite.pivot.x, PivotEps, part.Name + " pivot x");
                Assert.AreEqual(y1 * perUnit, sprite.pivot.y, PivotEps, part.Name + " pivot y");
                Assert.AreEqual((x1 - x0) * perUnit, sprite.rect.width, PivotEps, part.Name + " width");
                Assert.AreEqual((y1 - y0) * perUnit, sprite.rect.height, PivotEps, part.Name + " height");
            }

            Sprite leg = sprites["prisoner_nearLeg"];
            Assert.AreEqual(leg.rect.width * 0.5f, leg.pivot.x, PivotEps, "a leg hangs from the middle of its top");
            Assert.AreEqual(leg.rect.height, leg.pivot.y, PivotEps);
            Assert.AreEqual(FigureRaster.PixelsPerUnit, leg.pixelsPerUnit, PivotEps, "one world unit is one art unit");
        }
    }
}
