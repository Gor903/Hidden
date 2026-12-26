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
            AssertUnlike(Enum.GetValues(typeof(Ingredient)).Cast<Ingredient>().Select(food => "food_" + food.ToString().ToLowerInvariant()).ToArray(), BoxHalf, BoxHalf);
        }

        // A plant's state is seen from its shape too; the pot is the same for all.
        [Test]
        public void APlantsStates_DifferInOutline()
        {
            AssertUnlike(new[] { "garden_fresh", "garden_thirsty", "garden_dry", "garden_bloom" }, 60, 0);
        }

        static void AssertUnlike(string[] names, int up, int down)
        {
            const float MostAlike = 0.8f;
            bool[][] outlines = names.Select(name => FigureRaster.Render(Part(name).Shapes, -BoxHalf - 4, -up, BoxHalf + 4, down, 1).Select(p => p.A > 127).ToArray()).ToArray();
            for (int i = 0; i < outlines.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    int both = outlines[i].Zip(outlines[j], (a, b) => a && b).Count(x => x);
                    int any = outlines[i].Zip(outlines[j], (a, b) => a || b).Count(x => x);
                    Assert.Less((float)both / any, MostAlike, names[i] + " and " + names[j]);
                }
        }

        // The art has to fit the boxes the layouts give it.
        [Test]
        public void PlatesBooksAndPlants_FitTheirPlaces()
        {
            var workshop = new WorkshopLayout(1080f, 2400f);
            var library = new LibraryLayout(1080f, 2400f, LibraryLayout.MostBooks);
            var garden = new GardenLayout(1080f, 2400f);
            foreach (string name in new[] { "book_bands", "book_star", "book_stripe" }) AssertFits(name, LibraryLayout.BookUnit, library.Place(0), library.Foot(0));
            foreach (string name in new[] { "garden_fresh", "garden_thirsty", "garden_dry", "garden_bloom" })
            {
                Box cell = garden.Cell(0);
                AssertFits(name, GardenLayout.PlantUnit, new Box(cell.X, garden.Moist(0).Bottom, cell.W, garden.Water(0).Y - garden.Moist(0).Bottom), garden.Foot(0));
            }
            // The raised press must clear the bar of what is done.
            Assert.Greater(workshop.HeadUp.Y + Bounds(Part("work_press")).Y0 * WorkshopLayout.PressUnit, workshop.Bar.Bottom);
            Box plate = workshop.Plate(0);
            AssertFits("work_plate", WorkshopLayout.PlateUnit, plate, new Box(plate.X + plate.W / 2f, plate.Y + plate.H / 2f, 0f, 0f));
        }

        static void AssertFits(string name, float unit, Box place, Box pivot)
        {
            var art = Bounds(Part(name));
            var box = new Box(pivot.X + art.X0 * unit, pivot.Y + art.Y0 * unit, (art.X1 - art.X0) * unit, (art.Y1 - art.Y0) * unit);
            Assert.IsTrue(place.Contains(box), name + " " + box.X + " " + box.Y + " " + box.W + " " + box.H + " in " + place.X + " " + place.Y + " " + place.W + " " + place.H);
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
