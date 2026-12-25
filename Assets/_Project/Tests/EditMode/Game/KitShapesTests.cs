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
            CollectionAssert.IsSubsetOf(new[] { "ui_bill", "ui_ring", "kit_shard" }, names);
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
    }
}
