using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class KitShapesTests
    {
        [Test]
        public void EveryItem_HasADrawing_NamedAfterIt()
        {
            string[] names = KitShapes.All().Select(p => p.Name).ToArray();
            foreach (KitItemDef item in KitCatalogue.All) CollectionAssert.Contains(names, "kit_" + item.Id);
            CollectionAssert.IsSubsetOf(new[] { "ui_bill", "ui_ring", "kit_shard", "ui_envelope", "ui_eye", "ui_clock" }, names);
        }

        [Test]
        public void EveryItem_FitsTheConceptsBox()
        {
            foreach (PartArt part in KitShapes.All())
            {
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.IsTrue(x0 >= -24 && y0 >= -24 && x1 <= 24 && y1 <= 24, part.Name);
            }
        }

        [Test]
        public void TheKnockedOutGuard_HasAHeadAndACap()
        {
            string[] names = KitShapes.All().Select(p => p.Name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "guard_headOut", "guard_capOff" }, names);
            PartArt head = KitShapes.All().First(p => p.Name == "guard_headOut");
            FigureRaster.Bounds(head.Shapes, out _, out _, out _, out int bottom);
            Assert.AreEqual(1, bottom, "it sits on the neck like the head it replaces");
        }

        [Test]
        public void TheKnockedOutHead_IsSeenFromTheFront()
        {
            PartArt head = KitShapes.All().First(p => p.Name == "guard_headOut");
            FigureRaster.Bounds(head.Shapes, out int left, out _, out int right, out _);
            Assert.AreEqual(-left, right, "ears on both sides, so the two halves match");
        }

        [Test]
        public void TheShopAtlas_HasRoom()
        {
            var sizes = PrisonerShapes.All().Concat(ShopShapes.All()).Select(p =>
            {
                FigureRaster.Bounds(p.Shapes, out int x0, out int y0, out int x1, out int y1);
                return ((x1 - x0) * 8, (y1 - y0) * 8);
            }).ToList();
            Assert.DoesNotThrow(() => FigureRaster.Pack(sizes, 2048, 2));
        }
    }
}
