using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class PrisonerShapesTests
    {
        const int LevelAtlas = 512;
        const int LevelPixelsPerUnit = 2;
        const int ShopAtlas = 2048;
        const int ShopPixelsPerUnit = 8;
        const int Gap = 2;

        static readonly string[] SkinFields =
            { "nearHand", "farHand", "neckSide", "neckFront", "headSide", "headFront", "headBack", "hoodSide", "hoodFront", "hoodBack" };

        static readonly string[] OutfitFields =
        {
            "nearLeg", "farLeg", "nearArm", "farArm", "nearShoe", "farShoe", "nearShoeFront", "farShoeFront", "torsoSide", "torsoFront", "torsoBack",
        };

        static readonly Rgba EyeWhite = Rgba.Hex("#efe6da");

        static HashSet<string> Names(IEnumerable<PartArt> parts) => new HashSet<string>(parts.Select(p => p.Name));

        static PartArt Part(string name) => PrisonerShapes.All().Single(p => p.Name == name);

        static bool Has(HashSet<string> names, string id, string view) => names.Contains(id + "_" + view) || names.Contains(id + "_any");

        static bool SameColour(Rgba a, Rgba b) => a.R == b.R && a.G == b.G && a.B == b.B;

        [Test]
        public void EveryItem_HasItsParts()
        {
            HashSet<string> names = Names(PrisonerShapes.All());

            foreach (ItemDef item in Catalogue.Items)
            {
                if (item.Slot == ItemSlot.Skin)
                    foreach (string field in SkinFields) Assert.IsTrue(names.Contains(item.Id + "_" + field), item.Id + "_" + field);
                else if (item.Slot == ItemSlot.Outfit)
                    foreach (string field in OutfitFields) Assert.IsTrue(names.Contains(item.Id + "_" + field), item.Id + "_" + field);
                else if (!item.Free)
                {
                    Assert.IsTrue(Has(names, item.Id, "front"), item.Id + " front");
                    Assert.IsTrue(Has(names, item.Id, "side") || item.Slot == ItemSlot.Extra && Has(names, item.Id, "any"), item.Id + " side");
                }
            }
        }

        [Test]
        public void OnlySunglasses_LackABackView()
        {
            HashSet<string> names = Names(PrisonerShapes.All());

            foreach (ItemDef item in Catalogue.Items.Where(i => !i.Free && i.Slot >= ItemSlot.Cap))
                Assert.AreEqual(item.Id != "extra_sunglasses", Has(names, item.Id, "back"), item.Id);
        }

        [Test]
        public void EveryPart_BelongsToACatalogueItem()
        {
            foreach (PartArt part in PrisonerShapes.All())
                Assert.IsTrue(Catalogue.Items.Any(i => part.Name.StartsWith(i.Id + "_")), part.Name);
        }

        [Test]
        public void Names_AreUniqueAcrossBothLists()
        {
            CollectionAssert.AllItemsAreUnique(PrisonerShapes.All().Concat(ShopShapes.All()).Select(p => p.Name));
            CollectionAssert.AllItemsAreUnique(FigureShapes.All().Select(p => p.Name));
        }

        [Test]
        public void TheShopIcons_AreThere()
        {
            CollectionAssert.IsSupersetOf(Names(ShopShapes.All()),
                new[] { "icon_none", "icon_bracelet", "icon_beads", "icon_earring", "ui_back", "ui_turn", "ui_disc", "stage_window" });
        }

        [Test]
        public void OnlyTheDarkestTones_DrawEyeWhites()
        {
            foreach (string tone in new[] { "skin_tone_1", "skin_tone_2", "skin_tone_3", "skin_tone_4", "skin_tone_5" })
                foreach (string view in new[] { "headFront", "headSide", "hoodFront", "hoodSide" })
                {
                    bool whites = Part(tone + "_" + view).Shapes.Any(s => SameColour(s.Color, EyeWhite));
                    Assert.AreEqual(tone == "skin_tone_4" || tone == "skin_tone_5", whites, tone + "_" + view);
                }
        }

        [Test]
        public void ANinjaCoversTheSkin_AndNobodyElseDoes()
        {
            Assert.IsTrue(PrisonerShapes.CoversSkin("outfit_ninja"));
            foreach (ItemDef item in Catalogue.InSlot(ItemSlot.Outfit).Where(i => i.Id != "outfit_ninja"))
                Assert.IsFalse(PrisonerShapes.CoversSkin(item.Id), item.Id);
        }

        [Test]
        public void EveryPart_HasAShapeAndRendersSomething()
        {
            foreach (PartArt part in PrisonerShapes.All().Concat(ShopShapes.All()))
            {
                Assert.IsNotEmpty(part.Shapes, part.Name);
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.Greater(x1, x0, part.Name);
                Assert.Greater(y1, y0, part.Name);
                Assert.IsTrue(FigureRaster.Render(part.Shapes, x0, y0, x1, y1).Any(p => p.A > 0), part.Name);
            }
        }

        [Test]
        public void AMaskedShape_NeverPaintsOutsideItsMask()
        {
            Shape outline = new Shape(true, -5, -5, 5, 5, 0f, float.PositiveInfinity, Rgba.Hex("#ffffff"));
            Shape rect = new Shape(false, -8, -2, 8, 8, 0f, float.PositiveInfinity, Rgba.Hex("#ff0000")).Inside(outline);
            Shape polygon = Shape.Polygon(Rgba.Hex("#00ff00"), new[] { -9f, -9f, 9f, -9f, 9f, 9f }).Inside(outline);

            int inside = 0;
            for (float y = -10; y <= 10; y += 0.25f)
                for (float x = -10; x <= 10; x += 0.25f)
                    foreach (Shape shape in new[] { rect, polygon })
                    {
                        if (!shape.Contains(x, y)) continue;
                        inside++;
                        Assert.IsTrue(outline.Contains(x, y), "(" + x + ", " + y + ")");
                    }
            Assert.Greater(inside, 100, "the masks still let their own shape through");
            Assert.IsFalse(rect.Contains(7, 0), "inside the rectangle, outside the mask");
        }

        [Test]
        public void APolygon_FillsByTheEvenOddRule()
        {
            var star = new[] { 0f, -10f, 5.9f, 8.1f, -9.5f, -3.1f, 9.5f, -3.1f, -5.9f, 8.1f };
            Shape shape = Shape.Polygon(Rgba.Hex("#ffffff"), star);

            Assert.IsTrue(shape.Contains(0, -7), "a tip");
            Assert.IsFalse(shape.Contains(0, 0), "the middle is wound twice, so it is a hole");
            Assert.IsFalse(shape.Contains(0, -11), "above the bounds");
            Assert.IsFalse(shape.Contains(9, 7), "inside the bounds, outside the star");
        }

        [Test]
        public void ALevelFigure_PacksIntoTheLevelAtlas()
        {
            Assert.DoesNotThrow(() => FigureRaster.Pack(Sizes(FigureShapes.All(), LevelPixelsPerUnit), LevelAtlas, Gap));
        }

        [Test]
        public void TheShopFigures_PackIntoTheShopAtlas()
        {
            IReadOnlyList<PartArt> parts = PrisonerShapes.All().Concat(ShopShapes.All()).ToList();

            Assert.DoesNotThrow(() => FigureRaster.Pack(Sizes(parts, ShopPixelsPerUnit), ShopAtlas, Gap));
        }

        static (int Width, int Height)[] Sizes(IReadOnlyList<PartArt> parts, int pixelsPerUnit) => parts.Select(p =>
        {
            FigureRaster.Bounds(p.Shapes, out int x0, out int y0, out int x1, out int y1);
            return ((x1 - x0) * pixelsPerUnit, (y1 - y0) * pixelsPerUnit);
        }).ToArray();
    }
}
