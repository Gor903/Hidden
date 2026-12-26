using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    // The plates of the workshop, the books of the library and the plants of the garden on the screen.
    public class OrderScreensTests
    {
        const float GlideSeconds = 5f;
        const float Eps = 1f;

        [Test]
        public void TheLowestPlate_IsStamped_AndAnyOtherOnlyShakes()
        {
            var screen = (WorkshopScreen)JobStage.Open(JobCatalogue.Workshop);
            var job = (PlateStamp)screen.Running;
            int next = job.Next;
            int wrong = next == 0 ? 1 : 0;

            Assert.IsFalse(screen.Grab(JobHands.Middle(screen.Layout.Plate(wrong))));
            Assert.AreEqual(0, job.Count);
            Assert.AreEqual(wrong, screen.Shaken);
            Assert.AreEqual(string.Empty, screen.SampleText);
            screen.Step(GlideSeconds);
            Assert.AreEqual(-1, screen.Shaken);

            Assert.IsFalse(screen.Grab(JobHands.Middle(screen.Layout.Plate(next))), "a tap holds nothing");
            Assert.AreEqual("Stamped 1 of 12", screen.CountText);
            Assert.IsTrue(screen.Ticked(next));
            Assert.IsFalse(screen.Ticked(wrong));
            Assert.AreEqual(job.Number(next).ToString(), screen.SampleText);
        }

        [Test]
        public void ABook_ChangesPlacesOnlyWhereItBelongs()
        {
            var screen = (LibraryScreen)JobStage.Open(JobCatalogue.Library);
            var job = (BookShelves)screen.Running;
            int to = job.PlaceOf(0);
            int wrong = to == 1 ? 2 : 1;
            string number = screen.NumberText(0);
            string other = screen.NumberText(to);

            foreach (int place in new[] { wrong, to })
            {
                Assert.IsTrue(screen.Grab(JobHands.Middle(screen.Layout.Place(0))));
                Assert.AreEqual(DropFrame.None, screen.FramedPlace);
                Vector2 at = JobHands.Middle(screen.Layout.Place(place));
                screen.Drag(at);
                Assert.AreEqual(place, screen.FramedPlace);
                screen.Release(at);
                Assert.AreEqual(DropFrame.None, screen.FramedPlace);
                screen.Step(GlideSeconds);
                Assert.AreEqual(screen.Layout.Foot(0).X, screen.BookPosition(0).x, Eps);
                Assert.AreEqual(place == to ? other : number, screen.NumberText(0));
            }

            Assert.AreEqual(number, screen.NumberText(to));
            Assert.AreEqual(screen.Layout.Foot(to).X, screen.BookPosition(to).x, Eps);
            Assert.IsTrue(screen.Ticked(to));
            Assert.IsFalse(screen.Grab(JobHands.Middle(screen.Layout.Place(to))), "a book that stands right stays");
        }

        [Test]
        public void APlant_DrinksWhileTheCanIsHeldOnIt_AndThenFlowers()
        {
            var screen = (GardenScreen)JobStage.Open(JobCatalogue.Garden);
            var job = (PlantCare)screen.Running;
            int first = job.Next;
            Vector2 at = JobHands.Middle(screen.Layout.Cell(first));
            Assert.AreEqual("garden_thirsty", screen.PlantArt(first));
            Assert.IsFalse(screen.DropsShown);

            Assert.IsTrue(screen.Grab(at));
            screen.Step(0.8f);
            Assert.IsTrue(screen.DropsShown);
            Assert.AreEqual(screen.Layout.Water(first).W / 2f, screen.WaterWidth(first), Eps);
            screen.Release(at);
            Assert.IsFalse(screen.DropsShown);
            float moist = screen.MoistWidth(first);
            screen.Step(1f);
            Assert.Less(screen.MoistWidth(first), moist, "it dries on while nobody waters it");
            Assert.AreEqual(0, job.Count);

            JobHands.Play(screen);
            Assert.AreEqual("Watered 1 of 9", screen.CountText);
            Assert.AreEqual("garden_bloom", screen.PlantArt(first));
        }

        [Test]
        public void APlantThatDried_LooksIt()
        {
            var screen = (GardenScreen)JobStage.Open(JobCatalogue.Garden);
            int first = ((PlantCare)screen.Running).Next;
            screen.Step(6.1f);
            Assert.IsTrue(screen.Running.TimeUp);
            Assert.AreEqual("garden_dry", screen.PlantArt(first));
        }

        [Test]
        public void TheCan_IsTakenWhereItRests_AndNotFromTheHeader()
        {
            var screen = (GardenScreen)JobStage.Open(JobCatalogue.Garden);
            var job = (PlantCare)screen.Running;
            int first = job.Next;

            Assert.IsFalse(screen.Grab(JobHands.Middle(screen.Layout.Bar)));
            Assert.IsTrue(screen.Grab(JobHands.Middle(screen.Layout.Can)));
            screen.Drag(JobHands.Middle(screen.Layout.Cell(first)));
            screen.Step(0.5f);
            Assert.Greater(job.Water(first), 0f);
        }

        [Test]
        public void ABook_IsOfferedNoPlaceOnTheOtherShelf_AndComesBackFromOutside()
        {
            var screen = (LibraryScreen)JobStage.Open(JobCatalogue.Library);
            var job = (BookShelves)screen.Running;
            string number = screen.NumberText(0);
            int other = 0;
            for (int i = job.PerShelf; i < job.Total; i++)
                if (!job.InPlace(i)) other = i;

            Assert.IsTrue(screen.Grab(JobHands.Middle(screen.Layout.Place(0))));
            screen.Drag(JobHands.Middle(screen.Layout.Place(other)));
            Assert.AreEqual(DropFrame.None, screen.FramedPlace);
            screen.Release(JobHands.Middle(screen.Layout.Hint));
            screen.Step(GlideSeconds);
            Assert.AreEqual(number, screen.NumberText(0));
            Assert.AreEqual(screen.Layout.Foot(0).X, screen.BookPosition(0).x, Eps);
        }

        [Test]
        public void ATapOnAStampedPlate_ChangesNothing()
        {
            var screen = (WorkshopScreen)JobStage.Open(JobCatalogue.Workshop);
            var job = (PlateStamp)screen.Running;
            Vector2 at = JobHands.Middle(screen.Layout.Plate(job.Next));
            screen.Grab(at);
            screen.Grab(at);
            Assert.AreEqual(1, job.Count);
        }
    }
}
