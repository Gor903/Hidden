using System;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class JobShapesTests
    {
        const int BoxHalf = 24;

        static PartArt Part(string name) => JobShapes.All().Single(p => p.Name == name);

        static (int X0, int Y0, int X1, int Y1) Bounds(PartArt part)
        {
            FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
            return (x0, y0, x1, y1);
        }

        [Test]
        public void EveryIngredient_HasADrawing_ThatFitsItsBox()
        {
            foreach (Ingredient food in Enum.GetValues(typeof(Ingredient)))
            {
                var box = Bounds(Part("food_" + food.ToString().ToLowerInvariant()));
                Assert.IsTrue(box.X0 >= -BoxHalf && box.Y0 >= -BoxHalf && box.X1 <= BoxHalf && box.Y1 <= BoxHalf, food.ToString());
            }
        }

        // Without colours the ingredients must still tell apart, so no two outlines may cover nearly the same ground.
        [Test]
        public void TheIngredients_DifferInOutline_NotOnlyInColour()
        {
            const float MostAlike = 0.8f;
            bool[][] outlines = Enum.GetValues(typeof(Ingredient)).Cast<Ingredient>().Select(food =>
                FigureRaster.Render(Part("food_" + food.ToString().ToLowerInvariant()).Shapes, -BoxHalf, -BoxHalf, BoxHalf, BoxHalf, 1).Select(p => p.A > 127).ToArray()).ToArray();
            for (int i = 0; i < outlines.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    int both = outlines[i].Zip(outlines[j], (a, b) => a && b).Count(x => x);
                    int any = outlines[i].Zip(outlines[j], (a, b) => a || b).Count(x => x);
                    Assert.Less((float)both / any, MostAlike, (Ingredient)i + " and " + (Ingredient)j);
                }
        }

        // The rules say how big a spot is, so its drawing has to be as big as the screens believe.
        [Test]
        public void EverySpot_ReachesAsFarAsTheScreensCount()
        {
            foreach (string name in new[] { "dish_sauce", "dish_crumbs", "dish_grease", "clean_mud", "clean_puddle", "clean_prints" })
            {
                var box = Bounds(Part(name));
                int most = new[] { -box.X0, -box.Y0, box.X1, box.Y1 }.Max();
                Assert.That(most, Is.InRange(DishesLayout.SpotArtRadius - 2f, DishesLayout.SpotArtRadius + 1f), name);
            }
            Assert.AreEqual(DishesLayout.SpotArtRadius, CleaningLayout.SpotArtRadius);
        }

        [Test]
        public void TheAtlas_HasRoom_AndEveryNameIsItsOwn()
        {
            CollectionAssert.AllItemsAreUnique(JobShapes.All().Select(p => p.Name));
            var sizes = JobShapes.All().Select(Bounds).Select(b => ((b.X1 - b.X0) * JobShapes.PixelsPerUnit, (b.Y1 - b.Y0) * JobShapes.PixelsPerUnit)).ToList();
            Assert.DoesNotThrow(() => FigureRaster.Pack(sizes, JobShapes.AtlasSize, 2));
        }
    }
}
