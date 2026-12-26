using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class CookingScreenTests
    {
        const float GlideSeconds = 5f;

        CookingScreen screen;
        SoupCooking soup;

        void Open()
        {
            screen = (CookingScreen)JobStage.Open(JobCatalogue.Cooking);
            soup = (SoupCooking)screen.Running;
        }

        Vector2 Box(Ingredient food) => JobHands.Middle(screen.Layout.Ingredient((int)food));

        Vector2 Pot => JobHands.Middle(screen.Layout.PotFrame);

        void Carry(Ingredient food, Vector2 to)
        {
            Assert.IsTrue(screen.Grab(Box(food)));
            screen.Drag(to);
            screen.Release(to);
        }

        [Test]
        public void TheRecipe_ShowsItsFoodInOrder_AndTicksWhatIsIn()
        {
            Open();
            Assert.AreEqual("Soup 1 of 3", screen.RecipeText);
            for (int i = 0; i < soup.Steps; i++)
            {
                Assert.AreEqual("food_" + soup.At(i).ToString().ToLowerInvariant(), screen.StepFood(i).name);
                Assert.IsFalse(screen.Ticked(i));
            }

            Carry(soup.At(0), Pot);

            Assert.AreEqual("Added 1 of 12", screen.CountText);
            Assert.IsTrue(screen.Ticked(0));
            Assert.IsFalse(screen.Ticked(1));
            Assert.IsFalse(screen.CarriedShown, "it is in the pot");
        }

        [Test]
        public void TheWrongFood_OrTheFloor_GoesBackToItsBox()
        {
            Open();
            Carry(soup.At(1), Pot);
            Assert.AreEqual(0, soup.Count);
            Assert.IsTrue(screen.CarriedShown, "it is on its way back");
            screen.Step(GlideSeconds);
            Assert.IsFalse(screen.CarriedShown);

            Carry(soup.At(0), new Vector2(Pot.x, screen.Layout.Ledge.Bottom + 1f));
            Assert.AreEqual(0, soup.Count);
        }

        [Test]
        public void AFinishedSoup_BringsTheNextRecipe()
        {
            Open();
            JobHands.PlayTo(screen, soup.Steps);
            Assert.AreEqual("Soup 2 of 3", screen.RecipeText);
            for (int i = 0; i < soup.Steps; i++) Assert.IsFalse(screen.Ticked(i));
        }

        [Test]
        public void TheFrame_StandsRoundThePot_OnlyWhileFoodIsOverTheWall()
        {
            Open();
            Assert.IsTrue(screen.Grab(Box(Ingredient.Fish)));
            Assert.IsFalse(screen.PotFramed);
            screen.Drag(Pot);
            Assert.IsTrue(screen.PotFramed);
            screen.DropHeld();
            Assert.IsFalse(screen.PotFramed);
        }
    }
}
