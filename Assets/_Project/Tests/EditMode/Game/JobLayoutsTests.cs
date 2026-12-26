using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // Every job's boxes on every screen shape; the laundry has its own tests too.
    public class JobLayoutsTests
    {
        const float SmallestTap = 120f;

        static readonly (float W, float H)[] Screens = { (1080f, 2400f), (1080f, 1920f), (1080f, 2640f), (720f, 1600f), (1600f, 2560f), (966f, 2147f) };

        // The boxes that must stand apart, beside the ones every job has.
        static IEnumerable<Box> Own(JobLayout layout)
        {
            switch (layout)
            {
                case MailLayout mail:
                    return Enumerable.Range(0, MailLayout.Holes).Select(mail.Hole).Append(mail.Letter(0));
                case CookingLayout cooking:
                    return Enumerable.Range(0, CookingLayout.Boxes).Select(cooking.Ingredient).Append(cooking.Card).Append(cooking.PotFrame);
                case DishesLayout dishes:
                    return Enumerable.Range(0, new JobsConfig().dishes.plates).Select(dishes.Rack).Append(dishes.Shelf).Append(dishes.Sink);
                case CleaningLayout cleaning:
                    return new[] { cleaning.Floor, cleaning.Ledge };
                case WorkshopLayout workshop:
                    return Enumerable.Range(0, WorkshopLayout.MostPlates).Select(workshop.Plate).Append(workshop.Sample).Append(workshop.Bed);
                case LibraryLayout library:
                    return Enumerable.Range(0, LibraryLayout.Shelves).Select(library.Case);
                case GardenLayout garden:
                    return Enumerable.Range(0, GardenLayout.MostPlants).Select(garden.Cell);
                default:
                    return new Box[0];
            }
        }

        // What a finger must hit.
        static IEnumerable<Box> Taps(JobLayout layout)
        {
            switch (layout)
            {
                case MailLayout mail: return Enumerable.Range(0, MailLayout.Holes).Select(mail.Hole).Append(mail.Letter(0));
                case CookingLayout cooking: return Enumerable.Range(0, CookingLayout.Boxes).Select(cooking.Ingredient);
                case WorkshopLayout workshop: return Enumerable.Range(0, WorkshopLayout.MostPlates).Select(workshop.Plate);
                case LibraryLayout library: return Enumerable.Range(0, new JobsConfig().library.booksPerShelf * LibraryLayout.Shelves).Select(library.Place);
                case GardenLayout garden: return Enumerable.Range(0, GardenLayout.MostPlants).Select(garden.Cell);
                default: return new Box[0];
            }
        }

        static IEnumerable<JobLayout> All(float width, float height)
        {
            var jobs = new JobsConfig();
            yield return new LaundryLayout(width, height);
            yield return new MailLayout(width, height);
            yield return new CookingLayout(width, height, jobs.cooking.steps);
            yield return new CookingLayout(width, height, CookingLayout.MostSteps);
            yield return new DishesLayout(width, height, jobs.dishes.plates);
            yield return new CleaningLayout(width, height);
            yield return new WorkshopLayout(width, height);
            yield return new LibraryLayout(width, height, jobs.library.booksPerShelf);
            yield return new GardenLayout(width, height);
        }

        [Test]
        public void NothingOverlaps_OrLeavesTheScreen()
        {
            foreach ((float w, float h) in Screens)
                foreach (JobLayout layout in All(w, h))
                {
                    var boxes = new List<Box> { layout.Header, layout.Count, layout.Seconds, layout.Bar, layout.Hint };
                    boxes.AddRange(Own(layout));
                    for (int i = 0; i < boxes.Count; i++)
                    {
                        Assert.IsTrue(new Box(0f, 0f, w, h).Contains(boxes[i]), layout.GetType().Name + " " + w + "x" + h + " box " + i);
                        for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), layout.GetType().Name + " " + w + "x" + h + ": " + i + " over " + j);
                    }
                }
        }

        [Test]
        public void WhatAFingerTakes_IsBigEnough_OnThePhonesWeKnow()
        {
            foreach ((float w, float h) in Screens.Take(3))
                foreach (JobLayout layout in All(w, h))
                    foreach (Box box in Taps(layout))
                        Assert.IsTrue(box.W >= SmallestTap * layout.Unit && box.H >= SmallestTap * layout.Unit, layout.GetType().Name);
        }

        [Test]
        public void TheScreens_HaveRoomForEverythingTheNumbersAskFor()
        {
            var jobs = new JobsConfig();
            Assert.AreEqual(MailSort.Holes, MailLayout.Holes);
            Assert.AreEqual(SoupCooking.Kinds, CookingLayout.Boxes);
            Assert.LessOrEqual(jobs.cooking.steps, CookingLayout.MostSteps);
            Assert.LessOrEqual(jobs.dishes.plates, DishesLayout.MostPlates);
            Assert.LessOrEqual(jobs.dishes.spots, DishesLayout.MostSpots);
            Assert.LessOrEqual(jobs.workshop.plates, WorkshopLayout.MostPlates);
            Assert.LessOrEqual(jobs.library.shelves, LibraryLayout.Shelves);
            Assert.LessOrEqual(jobs.library.booksPerShelf, LibraryLayout.MostBooks);
            Assert.LessOrEqual(jobs.garden.plants, GardenLayout.MostPlants);
        }

        [Test]
        public void ALetterLetGoOnTheWall_MeansTheNearestHole_AndBelowItNone()
        {
            foreach ((float w, float h) in Screens)
            {
                var layout = new MailLayout(w, h);
                for (int i = 0; i < MailLayout.Holes; i++)
                {
                    Box hole = layout.Hole(i);
                    Assert.IsTrue(hole.Contains(layout.Opening(i)) && hole.Contains(layout.Number(i)) && !layout.Opening(i).Overlaps(layout.Number(i)));
                    Assert.AreEqual(i, layout.HoleAt(hole.X + 2f, hole.Y + 2f));
                    Assert.AreEqual(i, layout.HoleAt(hole.Right - 2f, hole.Bottom - 2f));
                }
                Assert.AreEqual(0, layout.HoleAt(-5f, 0f));
                Assert.AreEqual(9, layout.HoleAt(w + 5f, layout.Ledge.Y - 1f));
                Assert.AreEqual(-1, layout.HoleAt(w / 2f, layout.Ledge.Y));
            }
        }

        [Test]
        public void ARecipesSteps_StandInItsCard()
        {
            foreach ((float w, float h) in Screens)
                for (int steps = 1; steps <= CookingLayout.MostSteps; steps++)
                {
                    var layout = new CookingLayout(w, h, steps);
                    for (int i = 0; i < steps; i++)
                    {
                        Assert.IsTrue(layout.Card.Contains(layout.Step(i)) && layout.Step(i).Contains(layout.StepNumber(i)));
                        Assert.IsFalse(layout.Step(i).Overlaps(layout.CardTitle));
                    }
                    for (int i = 0; i < CookingLayout.Boxes; i++) Assert.IsTrue(layout.Ingredient(i).Contains(layout.IngredientLabel(i)));
                }
        }

        [Test]
        public void ThePlateAndTheFloor_AreAsBigAsTheRulesSay()
        {
            foreach ((float w, float h) in Screens)
            {
                var dishes = new DishesLayout(w, h, 6);
                Assert.AreEqual(2f * DishWash.PlateRadius, dishes.Plate.W / dishes.Unit, 0.01f);
                Assert.IsTrue(dishes.Water.Contains(dishes.Plate) && dishes.Sink.Contains(dishes.Water));
                var cleaning = new CleaningLayout(w, h);
                Assert.AreEqual(FloorMop.Width, cleaning.Floor.W / cleaning.Unit, 0.01f);
                Assert.AreEqual(FloorMop.Height, cleaning.Floor.H / cleaning.Unit, 0.01f);
            }
        }

        [Test]
        public void EveryBook_StandsInItsCase_AndAPointFindsItsPlace()
        {
            foreach ((float w, float h) in Screens)
            {
                var layout = new LibraryLayout(w, h, LibraryLayout.MostBooks);
                for (int place = 0; place < LibraryLayout.Shelves * LibraryLayout.MostBooks; place++)
                {
                    Box box = layout.Place(place);
                    Assert.IsTrue(layout.Inside(place / LibraryLayout.MostBooks).Contains(box));
                    if (place % LibraryLayout.MostBooks > 0) Assert.IsFalse(layout.Frame(place).Overlaps(layout.Place(place - 1)));
                    Assert.AreEqual(place, layout.PlaceAt(box.X + 1f, box.Y + 1f));
                    Assert.AreEqual(place, layout.PlaceAt(box.Right - 1f, box.Bottom - 1f));
                }
                Assert.AreEqual(-1, layout.PlaceAt(w / 2f, layout.Ledge.Y + layout.Ledge.H / 2f));
                Assert.AreEqual(-1, layout.PlaceAt(w / 2f, layout.Bar.Y));
            }
        }

        [Test]
        public void AGardenCell_HoldsItsBars_OverAndUnderThePlant()
        {
            foreach ((float w, float h) in Screens)
            {
                var layout = new GardenLayout(w, h);
                for (int i = 0; i < GardenLayout.MostPlants; i++)
                {
                    Assert.IsTrue(layout.Cell(i).Contains(layout.Card(i)) && layout.Card(i).Contains(layout.Moist(i)) && layout.Card(i).Contains(layout.Water(i)));
                    Assert.IsTrue(layout.Moist(i).Bottom < layout.Foot(i).Y && layout.Foot(i).Y <= layout.Water(i).Y);
                    Assert.AreEqual(i, layout.PlantAt(layout.Foot(i).X, layout.Foot(i).Y, GardenLayout.MostPlants));
                    Assert.AreEqual(-1, layout.PlantAt(layout.Foot(i).X, layout.Foot(i).Y, i));
                }
                Assert.AreEqual(-1, layout.PlantAt(w / 2f, layout.Bar.Y, GardenLayout.MostPlants));
            }
        }
    }
}
