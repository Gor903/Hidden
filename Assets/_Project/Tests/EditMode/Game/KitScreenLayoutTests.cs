using System.Collections.Generic;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class KitScreenLayoutTests
    {
        const float Eps = 0.01f;
        const int Cards = 6;

        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new KitScreenLayout(1080f, 2400f);
            Assert.AreEqual(1f, layout.Unit, Eps);
            Assert.AreEqual(372f, layout.Card(0).Y, Eps);
            Assert.AreEqual(520f, layout.Card(0).H, Eps);
            Assert.AreEqual(1652f, layout.Name.Y, Eps);
            Assert.AreEqual(2196f, layout.Button.Y, Eps);
            Assert.AreEqual(2352f, layout.Button.Bottom, Eps);
            Assert.AreEqual(1040f, layout.Card(2).Right, Eps);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new KitScreenLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Heading, layout.Sub, layout.Name, layout.InfoText, layout.Chip(0f, 100f), layout.Choice, layout.Button };
            for (int i = 0; i < Cards; i++) boxes.Add(layout.Card(i));
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(boxes[i].X >= -Eps && boxes[i].Y >= -Eps && boxes[i].Right <= width + Eps && boxes[i].Bottom <= height + Eps, "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(Overlap(boxes[i], boxes[j]), i + " over " + j);
            }
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + Eps);
        }

        [Test]
        public void ThePiecesOfACard_StayInside_AndApart()
        {
            var layout = new KitScreenLayout(1080f, 2400f);
            Box card = layout.Card(0);
            var parts = new[] { layout.CardTag(170f), layout.CardPicture, layout.CardName, layout.CardPrice, layout.CardTaken };
            for (int i = 0; i < parts.Length; i++)
            {
                Assert.IsTrue(parts[i].X >= 0f && parts[i].Y >= 0f && parts[i].Right <= card.W && parts[i].Bottom <= card.H, "part " + i);
                if (i > 0) Assert.LessOrEqual(parts[i - 1].Bottom, parts[i].Y, "part " + i);
            }
        }

        [Test]
        public void WithThePlus_TheBalanceMovesLeft_AndThePlusMatchesTheConcept()
        {
            var layout = new KitScreenLayout(1080f, 2400f, true);

            Assert.AreEqual(912f, layout.Balance.Right, Eps);
            Assert.AreEqual(360f, layout.Balance.W, Eps);
            Assert.AreEqual(956f, layout.Plus.X, Eps);
            Assert.AreEqual(58f, layout.Plus.Y, Eps);
            Assert.AreEqual(76f, layout.Plus.W, Eps);
            Assert.AreEqual(934f, layout.PlusTap.X, Eps);
            Assert.AreEqual(1080f, layout.PlusTap.Right, Eps);
            Assert.AreEqual(192f, layout.PlusTap.H, Eps);
            Assert.AreEqual(440f, new KitScreenLayout(1080f, 2400f).Balance.W, Eps, "without it nothing moves");
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void ThePlus_IsBigEnoughToTap_InTheHeader_AndApart(float width, float height)
        {
            var layout = new KitScreenLayout(width, height, true);

            Assert.IsTrue(layout.Header.Contains(layout.Plus) && layout.Header.Contains(layout.PlusTap));
            Assert.IsTrue(layout.PlusTap.Contains(layout.Plus));
            Assert.IsTrue(layout.Plus.Contains(layout.PlusAcross) && layout.Plus.Contains(layout.PlusUp));
            Assert.GreaterOrEqual(layout.PlusTap.W, 120f * System.Math.Min(1f, width / 1080f) - Eps);
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + Eps);
            Assert.LessOrEqual(layout.Balance.Right, layout.PlusTap.X + Eps);
            Assert.IsFalse(layout.PlusTap.Overlaps(layout.BackTap));
            Assert.LessOrEqual(layout.PlusTap.Right, width + Eps);
        }

        static bool Overlap(Box a, Box b) => a.X < b.Right - Eps && b.X < a.Right - Eps && a.Y < b.Bottom - Eps && b.Y < a.Bottom - Eps;
    }
}
