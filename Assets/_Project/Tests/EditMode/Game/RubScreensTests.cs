using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    // The sponge and the mop on the screen; what rubbing does is RubJobTests' business.
    public class RubScreensTests
    {
        const float GlideSeconds = 5f;

        [Test]
        public void AWashedPlate_GoesToTheShelf_AndADirtyOneComes()
        {
            var screen = (DishesScreen)JobStage.Open(JobCatalogue.Dishes);
            var dishes = (DishWash)screen.Running;
            Assert.IsFalse(screen.Racked(0));

            JobHands.PlayTo(screen, 1);

            Assert.AreEqual("Washed 1 of 6", screen.CountText);
            Assert.IsTrue(screen.Racked(0));
            Assert.IsFalse(screen.Racked(1));
            for (int i = 0; i < dishes.Plate.Total; i++) Assert.IsTrue(screen.SpotShown(i), "spot " + i + " of the next plate");
            screen.Step(GlideSeconds);
            Assert.AreEqual("30 s", screen.SecondsText, "35 seconds, counting down");
        }

        [Test]
        public void OnlyTheSpotUnderTheTool_GoesAway()
        {
            var screen = (CleaningScreen)JobStage.Open(JobCatalogue.Cleaning);
            var floor = (FloorMop)screen.Running;
            JobHands.PlayTo(screen, 1);
            int shown = 0;
            for (int i = 0; i < floor.Total; i++)
            {
                Assert.AreEqual(floor.Spots.Left(i) > 0f, screen.SpotShown(i), "spot " + i);
                if (screen.SpotShown(i)) shown++;
            }
            Assert.AreEqual(floor.Total - floor.Count, shown);
            Assert.Greater(shown, 0);
        }

        // Two far taps are two places, not one long stroke between them.
        [Test]
        public void LiftingTheFinger_EndsTheStroke()
        {
            var screen = (CleaningScreen)JobStage.Open(JobCatalogue.Cleaning);
            var floor = (FloorMop)screen.Running;
            Box box = screen.Layout.Floor;
            for (int i = 0; i < 50; i++)
            {
                foreach (Vector2 at in new[] { new Vector2(box.X + 1f, box.Y + 1f), new Vector2(box.Right - 1f, box.Bottom - 1f) })
                {
                    Assert.IsTrue(screen.Grab(at));
                    screen.Release(at);
                }
            }
            for (int i = 0; i < floor.Total; i++) Assert.AreEqual(1f, floor.Spots.Left(i));
        }

        [Test]
        public void TheMop_IsTakenWhereItRests_AndNotFromTheHeader()
        {
            var screen = (CleaningScreen)JobStage.Open(JobCatalogue.Cleaning);
            var floor = (FloorMop)screen.Running;
            Vector2 spot = new Vector2(screen.Layout.Floor.X, screen.Layout.Floor.Y) + new Vector2(floor.Spots.At(0).X, floor.Spots.At(0).Y) * screen.Layout.Unit;

            Assert.IsFalse(screen.Grab(JobHands.Middle(screen.Layout.Bar)));
            Assert.IsTrue(screen.Grab(JobHands.Middle(screen.Layout.Mop)));
            screen.Drag(spot);
            Assert.Less(floor.Spots.Left(0), 1f);
        }

        [Test]
        public void ASecondFinger_DoesNotRub()
        {
            var screen = (CleaningScreen)JobStage.Open(JobCatalogue.Cleaning);
            var floor = (FloorMop)screen.Running;
            Box box = screen.Layout.Floor;
            Vec2 at = floor.Spots.At(0);
            Vector2 spot = new Vector2(box.X, box.Y) + new Vector2(at.X, at.Y) * screen.Layout.Unit;
            Assert.IsTrue(screen.Grab(new Vector2(box.X, box.Y), 0));
            Assert.IsFalse(screen.Grab(spot, 1));
            for (int i = 0; i < 20; i++)
            {
                screen.Drag(spot + new Vector2(-100f, 0f), 1);
                screen.Drag(spot + new Vector2(100f, 0f), 1);
            }
            Assert.AreEqual(1f, floor.Spots.Left(0));
        }

        [Test]
        public void AFingerHeldWhenTheTimeRanOut_DoesNothingInTheNextTry()
        {
            var screen = (DishesScreen)JobStage.Open(JobCatalogue.Dishes);
            Vector2[] path = JobHands.Move(screen);
            Assert.IsTrue(screen.Grab(path[0]));
            screen.Step(100f);
            Assert.IsFalse(screen.IsHolding);

            screen.Open(JobTasks.New(JobCatalogue.Dishes, new PrisonConfig(), 8), JobStage.Pay);
            var next = (DishWash)screen.Running;
            for (int i = 0; i < 20; i++)
                foreach (Vector2 at in path) screen.Drag(at);
            screen.Release(path[path.Length - 1]);

            Assert.AreEqual(0, next.Count);
            for (int i = 0; i < next.Plate.Total; i++) Assert.AreEqual(1f, next.Plate.Left(i));
        }
    }
}
