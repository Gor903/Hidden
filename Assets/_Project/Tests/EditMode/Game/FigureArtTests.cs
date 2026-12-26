using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hidden.Core;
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
        const int TonesCount = 5;
        const int OutfitsCount = 5;
        const int WearCount = 10;
        const int WearViews = 3;
        const int LooseLevelSprites = 5;
        const int LooseShopSprites = 22;
        const int LoosePrisonSprites = 25;

        static T Load<T>(string path) where T : ScriptableObject
        {
            var set = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(set, "No art set at " + path + "; run tools/bootstrap.sh setup.");
            return set;
        }

        static FigureArtSet LevelSet() => Load<FigureArtSet>(FigureArtBuilder.SetPath);

        static ShopArtSet ShopSet() => Load<ShopArtSet>(FigureArtBuilder.ShopSetPath);

        static PrisonArtSet PrisonSet() => Load<PrisonArtSet>(FigureArtBuilder.PrisonSetPath);

        static IEnumerable<(string Name, Sprite Sprite)> Sprites(object target, string path)
        {
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = field.GetValue(target);
                if (field.FieldType == typeof(Sprite)) yield return (path + field.Name, (Sprite)value);
                else if (value is Array array)
                {
                    for (int i = 0; i < array.Length; i++)
                        foreach (var inner in Sprites(array.GetValue(i), path + field.Name + "[" + i + "].")) yield return inner;
                }
                else if (value != null && field.FieldType.IsClass && field.FieldType != typeof(string) && field.FieldType.IsDefined(typeof(SerializableAttribute), false))
                    foreach (var inner in Sprites(value, path + field.Name + ".")) yield return inner;
            }
        }

        static int SpriteFields(Type type) => type.GetFields().Count(f => f.FieldType == typeof(Sprite));

        static int PrisonerSprites => TonesCount * SpriteFields(typeof(ToneArt)) + OutfitsCount * SpriteFields(typeof(BodyArt)) + WearCount * WearViews;

        // Only the view from behind the sunglasses has nothing to show.
        static void AssertAllSet(object set, PrisonerArt prisoner, int expected)
        {
            var all = Sprites(set, string.Empty).ToList();
            Assert.AreEqual(expected, all.Count);

            string sunglasses = "prisoner.wear[" + Array.FindIndex(prisoner.wear, w => w.id == "extra_sunglasses") + "].back";
            foreach (var (name, sprite) in all)
            {
                if (name == sunglasses) Assert.IsNull(sprite, name + " should be empty");
                else Assert.IsNotNull(sprite, name + " is not set");
            }
        }

        [Test]
        public void ArtSet_EverySpriteIsSet()
        {
            FigureArtSet set = LevelSet();
            AssertAllSet(set, set.prisoner, PrisonerSprites + SpriteFields(typeof(CharacterArt)) + LooseLevelSprites);
        }

        [Test]
        public void ShopArtSet_EverySpriteIsSet()
        {
            ShopArtSet set = ShopSet();
            AssertAllSet(set, set.prisoner, PrisonerSprites + LooseShopSprites);
        }

        [Test]
        public void PrisonArtSet_EverySpriteIsSet()
        {
            PrisonArtSet set = PrisonSet();
            var all = Sprites(set, string.Empty).ToList();
            Assert.AreEqual(LoosePrisonSprites + PrisonShapes.Neighbours.Length * SpriteFields(typeof(InmateArt)) + SpriteFields(typeof(CharacterArt)), all.Count);
            foreach (var (name, sprite) in all) Assert.IsNotNull(sprite, name + " is not set");
            Assert.AreEqual(PrisonShapes.Neighbours.Length, set.inmates.Length);
        }

        static JobArtSet JobSet()
        {
            var set = AssetDatabase.LoadAssetAtPath<JobArtSet>(FigureArtBuilder.JobSetPath);
            Assert.IsNotNull(set, "No job art; run tools/bootstrap.sh setup.");
            return set;
        }

        [Test]
        public void JobArtSet_EveryDrawingIsSet_AndEveryIngredientIsNamed()
        {
            JobArtSet set = JobSet();
            var all = Sprites(set, string.Empty).ToList();
            Assert.AreEqual(JobShapes.All().Count, all.Count, "a drawing without a field, or a field without a drawing");
            foreach (var (name, sprite) in all) Assert.IsNotNull(sprite, name + " is not set");
            foreach (Ingredient food in Enum.GetValues(typeof(Ingredient))) Assert.AreEqual("food_" + food.ToString().ToLowerInvariant(), set.Food(food).name);
            Assert.Throws<ArgumentOutOfRangeException>(() => set.Food((Ingredient)99));
        }

        [Test]
        public void ThePrisonArtSet_NamesAJobAndAClothesDrawing_ForEveryOne()
        {
            PrisonArtSet set = PrisonSet();
            foreach (JobDef job in JobCatalogue.All) Assert.AreEqual("job_" + job.Id, set.Job(job.Id).name);
            foreach (ClothesKind kind in Enum.GetValues(typeof(ClothesKind))) Assert.AreEqual("clothes_" + kind.ToString().ToLowerInvariant(), set.Clothes(kind).name);
            Assert.Throws<ArgumentOutOfRangeException>(() => set.Job("nope"));
            Assert.Throws<ArgumentOutOfRangeException>(() => set.Clothes((ClothesKind)99));
        }

        [Test]
        public void ThePrisonArtSet_NamesADrawing_ForEveryThing()
        {
            PrisonArtSet set = PrisonSet();
            foreach (ThingDef thing in ThingCatalogue.All) Assert.AreEqual("thing_" + thing.Id, set.Thing(thing.Id).name);
            Assert.Throws<ArgumentOutOfRangeException>(() => set.Thing("nope"));
        }

        static void AssertOneTexture(object set, int size)
        {
            Texture2D[] textures = Sprites(set, string.Empty).Where(s => s.Sprite != null).Select(s => s.Sprite.texture).Distinct().ToArray();

            Assert.AreEqual(1, textures.Length, "figures on two textures cost a draw call each");
            Assert.AreEqual(size, textures[0].width);
            Assert.AreEqual(size, textures[0].height);
        }

        [Test]
        public void AllSprites_ShareOneTexture()
        {
            AssertOneTexture(LevelSet(), FigureArtBuilder.AtlasSize);
            AssertOneTexture(ShopSet(), FigureArtBuilder.ShopAtlasSize);
            AssertOneTexture(PrisonSet(), PrisonShapes.AtlasSize);
            AssertOneTexture(JobSet(), JobShapes.AtlasSize);
        }

        [Test]
        public void TheShopAtlas_IsCompressed()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(FigureArtBuilder.ShopTexturePath);
            Assert.IsNotNull(importer, "No shop atlas; run tools/bootstrap.sh setup.");
            Assert.AreEqual(TextureImporterCompression.CompressedHQ, importer.textureCompression, "16 MB uncompressed is too much for one screen");
        }

        static Dictionary<string, Sprite> AssertSlices(IEnumerable<PartArt> parts, string texturePath, int perUnit)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToDictionary(s => s.name);

            foreach (PartArt part in parts)
            {
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.IsTrue(sprites.TryGetValue(part.Name, out Sprite sprite), part.Name + " is not in " + texturePath);
                Assert.AreEqual(-x0 * perUnit, sprite.pivot.x, PivotEps, part.Name + " pivot x");
                Assert.AreEqual(y1 * perUnit, sprite.pivot.y, PivotEps, part.Name + " pivot y");
                Assert.AreEqual((x1 - x0) * perUnit, sprite.rect.width, PivotEps, part.Name + " width");
                Assert.AreEqual((y1 - y0) * perUnit, sprite.rect.height, PivotEps, part.Name + " height");
            }
            return sprites;
        }

        static void AssertPivots(IEnumerable<PartArt> parts, string texturePath, int perUnit, string legName = "outfit_classic_nearLeg")
        {
            Sprite leg = AssertSlices(parts, texturePath, perUnit)[legName];
            Assert.AreEqual(leg.rect.width * 0.5f, leg.pivot.x, PivotEps, "a leg hangs from the middle of its top");
            Assert.AreEqual(leg.rect.height, leg.pivot.y, PivotEps);
            Assert.AreEqual(perUnit, leg.pixelsPerUnit, PivotEps, "one world unit is one art unit");
        }

        [Test]
        public void Pivots_SitOnTheJoint() => AssertPivots(FigureShapes.All(), FigureArtBuilder.TexturePath, FigureRaster.PixelsPerUnit);

        [Test]
        public void ShopPivots_SitOnTheJoint() =>
            AssertPivots(PrisonerShapes.All().Concat(ShopShapes.All()), FigureArtBuilder.ShopTexturePath, FigureArtBuilder.ShopPixelsPerUnit);

        [Test]
        public void PrisonPivots_SitOnTheJoint() =>
            AssertPivots(PrisonShapes.All(), FigureArtBuilder.PrisonTexturePath, PrisonShapes.PixelsPerUnit, "officer_nearLeg");

        [Test]
        public void JobPivots_SitOnTheJoint() => AssertSlices(JobShapes.All(), FigureArtBuilder.JobTexturePath, JobShapes.PixelsPerUnit);

        static Look With(params string[] ids)
        {
            Look look = Look.Default;
            foreach (string id in ids)
            {
                Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
                look = look.With(item);
            }
            return look;
        }

        static WearSprites Layer(DressedArt dressed, WearLayer layer) => dressed.layers[(int)layer];

        [Test]
        public void EveryItem_IsInTheArtSet()
        {
            foreach (PrisonerArt art in new[] { LevelSet().prisoner, ShopSet().prisoner })
            {
                CollectionAssert.AreEqual(Catalogue.InSlot(ItemSlot.Skin).Select(i => i.Id), art.tones.Select(t => t.id));
                CollectionAssert.AreEqual(Catalogue.InSlot(ItemSlot.Outfit).Select(i => i.Id), art.outfits.Select(o => o.id));
                CollectionAssert.AreEqual(Catalogue.Items.Where(i => !i.Free && i.Slot >= ItemSlot.Cap).Select(i => i.Id), art.wear.Select(w => w.id));
            }
        }

        [Test]
        public void Dress_PutsEveryItemOnItsOwnLayer()
        {
            DressedArt dressed = LevelSet().prisoner.Dress(With("skin_tone_3", "outfit_guard", "cap_beanie", "extra_gold_chain", "extra_gold_bracelet",
                "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses"));

            Assert.AreEqual("outfit_guard_torsoFront", dressed.body.torsoFront.name);
            Assert.AreEqual("skin_tone_3_headSide", dressed.body.headSide.name);
            Assert.AreEqual(WearRig.LayerCount, dressed.layers.Length);
            Assert.AreEqual("skin_tone_3_neckSide", Layer(dressed, WearLayer.Neck).Side.name);
            Assert.AreEqual("skin_tone_3_neckFront", Layer(dressed, WearLayer.Neck).Back.name);
            Assert.AreEqual("skin_tone_3_nearHand", Layer(dressed, WearLayer.NearHand).Front.name);
            Assert.AreEqual("skin_tone_3_farHand", Layer(dressed, WearLayer.FarHand).Front.name);
            Assert.AreEqual("extra_gold_chain_front", Layer(dressed, WearLayer.Chest).Front.name);
            Assert.AreEqual("extra_gold_bracelet_any", Layer(dressed, WearLayer.RightWrist).Back.name);
            Assert.AreEqual("extra_prayer_beads_any", Layer(dressed, WearLayer.LeftHand).Side.name);
            Assert.AreEqual("extra_gold_earring_side", Layer(dressed, WearLayer.LeftEar).Side.name);
            Assert.AreEqual("extra_sunglasses_front", Layer(dressed, WearLayer.Face).Front.name);
            Assert.AreEqual("cap_beanie_back", Layer(dressed, WearLayer.Crown).Back.name);
        }

        [Test]
        public void Dress_ANinja_WearsTheHoodAndHidesTheSkin()
        {
            DressedArt dressed = LevelSet().prisoner.Dress(With("skin_tone_5", "outfit_ninja"));

            Assert.AreEqual("skin_tone_5_hoodFront", dressed.body.headFront.name);
            Assert.AreEqual("skin_tone_5_hoodSide", dressed.body.headSide.name);
            Assert.AreEqual("skin_tone_5_hoodBack", dressed.body.headBack.name);
            foreach (WearSprites layer in dressed.layers) Assert.IsTrue(layer.Side == null && layer.Front == null && layer.Back == null);
        }

        [Test]
        public void Dress_AnItemWithoutArt_FallsBackToTheFirst()
        {
            PrisonerArt full = LevelSet().prisoner;
            var old = new PrisonerArt { tones = full.tones.Take(1).ToArray(), outfits = full.outfits.Take(1).ToArray() };

            DressedArt dressed = old.Dress(With("skin_tone_4", "outfit_gold", "cap_red"));

            Assert.AreEqual("skin_tone_1_headFront", dressed.body.headFront.name);
            Assert.AreEqual("outfit_classic_torsoFront", dressed.body.torsoFront.name);
            Assert.IsNull(Layer(dressed, WearLayer.Crown).Front, "a missing cap is no cap");
        }

        [Test]
        public void ThePlainOfficer_HasEmptyLayers()
        {
            CharacterArt officer = LevelSet().officer;
            DressedArt plain = DressedArt.Plain(officer);

            Assert.AreSame(officer, plain.body);
            Assert.AreEqual(WearRig.LayerCount, plain.layers.Length);
            Assert.IsTrue(plain.layers.All(l => l.Side == null && l.Front == null && l.Back == null));
        }
    }
}
