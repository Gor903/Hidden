using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class PrisonShapesTests
    {
        const int IconHalf = 24;
        // The library's green book leans out past the box, as in the concept.
        const int IconSlack = IconHalf + 1;

        static string[] Names() => PrisonShapes.All().Select(p => p.Name).ToArray();

        [Test]
        public void EveryNeighbour_HasHisOwnHeadHandsAndProp()
        {
            Assert.AreEqual(PrisonMap.Rooms - 1, PrisonShapes.Neighbours.Length);
            foreach (string name in PrisonShapes.Neighbours)
                CollectionAssert.IsSubsetOf(new[] { "head", "neck", "nearHand", "farHand", "prop" }.Select(p => "inmate_" + name + "_" + p), Names());
        }

        [Test]
        public void EveryJobAndEveryKindOfClothes_HasADrawing()
        {
            foreach (JobDef job in JobCatalogue.All) CollectionAssert.Contains(Names(), "job_" + job.Id);
            CollectionAssert.IsSubsetOf(new[] { "clothes_prisoners", "clothes_sheets", "clothes_guards" }, Names());
            CollectionAssert.AllItemsAreUnique(Names());
        }

        [Test]
        public void EveryJobIcon_FitsTheConceptsBox()
        {
            foreach (PartArt part in PrisonShapes.All().Where(p => p.Name.StartsWith("job_")))
            {
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.IsTrue(x0 >= -IconSlack && y0 >= -IconHalf && x1 <= IconSlack && y1 <= IconHalf, part.Name);
            }
        }

        [Test]
        public void EveryThing_HasADrawing_ThatFitsTheConceptsBox()
        {
            CollectionAssert.IsSubsetOf(new[] { "sign_letter", "sign_bubble", "sign_bill", "sign_pointer" }, Names());
            foreach (ThingDef thing in ThingCatalogue.All)
            {
                PartArt part = PrisonShapes.All().Single(p => p.Name == "thing_" + thing.Id);
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.IsTrue(x0 >= -IconHalf && y0 >= -IconHalf && x1 <= IconHalf && y1 <= IconHalf, thing.Id);
            }
        }

        [Test]
        public void ThePrisonAtlas_HasRoom()
        {
            var sizes = PrisonShapes.All().Select(p =>
            {
                FigureRaster.Bounds(p.Shapes, out int x0, out int y0, out int x1, out int y1);
                return ((x1 - x0) * PrisonShapes.PixelsPerUnit, (y1 - y0) * PrisonShapes.PixelsPerUnit);
            }).ToList();
            Assert.DoesNotThrow(() => FigureRaster.Pack(sizes, PrisonShapes.AtlasSize, 2));
        }

        // In the concept's jobs list the yellow book stands and the green one leans to the right.
        [Test]
        public void TheLibraryIcon_HasTheYellowBookUpright_AndTheGreenOneLeaning()
        {
            Shape[] books = PrisonShapes.All().First(p => p.Name == "job_library").Shapes;
            Shape yellow = books.Single(s => s.Color.R == 0xFF && s.Color.G == 0xD9 && s.Color.B == 0x8A);
            Shape green = books.Single(s => s.Color.R == 0x97 && s.Color.G == 0xC4 && s.Color.B == 0x59);
            Assert.AreEqual(9f, yellow.X1 - yellow.X0, 0.01f);
            Assert.Greater(green.X1 - green.X0, 8f + 1f);
            Assert.IsTrue(green.Contains(20.8f, -14f), "its top is right of where an upright book would end");
            Assert.IsFalse(green.Contains(13f, -14f), "so its top is not where an upright book's would be");
        }
    }
}
