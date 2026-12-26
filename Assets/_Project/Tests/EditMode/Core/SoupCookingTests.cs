using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class SoupCookingTests
    {
        static SoupCooking New(ulong seed, int recipes = 3, int steps = 4) => new SoupCooking(new CookingConfig { recipes = recipes, steps = steps }, seed);

        static Ingredient[] Recipe(SoupCooking soup) => Enumerable.Range(0, soup.Steps).Select(soup.At).ToArray();

        static Ingredient Other(Ingredient than) => (Ingredient)(((int)than + 1) % SoupCooking.Kinds);

        [Test]
        public void ARecipe_NamesNothingTwice_AndTheSeedDecidesIt()
        {
            Assert.AreEqual(SoupCooking.Kinds, Enum.GetValues(typeof(Ingredient)).Length);
            for (ulong seed = 0; seed < 50; seed++) CollectionAssert.AllItemsAreUnique(Recipe(New(seed)));
            CollectionAssert.AreEqual(Recipe(New(4)), Recipe(New(4)));
            Assert.Greater(Enumerable.Range(0, 20).Select(s => string.Join(",", Recipe(New((ulong)s)))).Distinct().Count(), 10);
        }

        [Test]
        public void OnlyTheNextIngredient_GoesIn()
        {
            SoupCooking soup = New(4);
            Assert.IsFalse(soup.Add(soup.At(1)), "a later one of the recipe is too early");
            Assert.IsFalse(soup.Add(Other(soup.At(0))));
            Assert.AreEqual(0, soup.Count);
            Assert.IsTrue(soup.Add(soup.At(0)));
            Assert.AreEqual(1, soup.Added);
            Assert.IsFalse(soup.Add(soup.At(0)), "never the same one again");
        }

        [Test]
        public void AFullPot_BringsTheNextRecipe_AndTheLastOneEnds()
        {
            SoupCooking soup = New(4);
            for (int i = 0; i < soup.Total; i++)
            {
                Assert.AreEqual(i / soup.Steps, soup.Recipe);
                Assert.AreEqual(i % soup.Steps, soup.Added);
                Assert.IsTrue(soup.Add(soup.At(soup.Added)));
            }
            Assert.IsTrue(soup.Done);
            Assert.AreEqual(2, soup.Recipe, "the last recipe stays in sight");
            Assert.AreEqual(soup.Steps, soup.Added);
            Assert.IsFalse(soup.Add(Ingredient.Salt));
            Assert.Throws<ArgumentException>(() => New(1, 1, SoupCooking.Kinds + 1));
        }
    }
}
