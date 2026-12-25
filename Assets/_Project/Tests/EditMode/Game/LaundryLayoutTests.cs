using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class LaundryLayoutTests
    {
        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new LaundryLayout(1080f, 2400f);
            Assert.AreEqual(1000f, layout.Belt.Y, 0.01f);
            Assert.AreEqual(1720f, layout.Basket(0).Y, 0.01f);
            Assert.AreEqual(190f, layout.BasketMiddle(0).X, 0.01f);
            Assert.AreEqual(890f, layout.BasketMiddle(2).X, 0.01f);
            Assert.AreEqual(LaundrySort.Kinds, LaundryLayout.Baskets);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new LaundryLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Sorted, layout.Seconds, layout.Bar, layout.Belt, layout.Ledge, layout.Hint };
            for (int i = 0; i < LaundryLayout.Baskets; i++)
            {
                boxes.Add(layout.Basket(i));
                boxes.Add(layout.BasketLabel(i));
            }
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(new Box(0f, 0f, width, height).Contains(boxes[i]), "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), i + " over " + j);
            }
            Assert.IsTrue(layout.Hint.Contains(layout.Finish));
            Assert.LessOrEqual(layout.Title.Right, layout.Pay.X + 0.01f);
            for (int place = 1; place < LaundryLayout.Places; place++) Assert.IsFalse(layout.Piece(place).Overlaps(layout.Piece(place - 1)));
            Assert.IsTrue(layout.Wall.Contains(new Box(layout.Piece(0).X, layout.Piece(0).Y, layout.Piece(0).W, layout.Piece(0).H)));
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1600f, 2560f)]
        public void LettingGoBelowTheBelt_MeansTheNearestBasket(float width, float height)
        {
            var layout = new LaundryLayout(width, height);
            for (int i = 0; i < LaundryLayout.Baskets; i++)
            {
                Box basket = layout.Basket(i);
                Assert.AreEqual(i, layout.BasketAt(basket.X + basket.W / 2f, basket.Y + 5f));
                Assert.AreEqual(i, layout.BasketAt(basket.X + 20f * layout.Unit, layout.Ledge.Bottom + 5f));
                Assert.AreEqual(-1, layout.BasketAt(basket.X, layout.Belt.Y));
            }
            Assert.AreEqual(0, layout.BasketAt(-5f, height));
            Assert.AreEqual(2, layout.BasketAt(width + 5f, height));
        }

        [Test]
        public void TheFrame_HugsItsBasket_AsInTheConcept()
        {
            var layout = new LaundryLayout(1080f, 2400f);
            Box frame = layout.BasketFrame(0);
            Assert.AreEqual(26f, frame.X, 0.01f);
            Assert.AreEqual(1716f, frame.Y, 0.01f);
            Assert.AreEqual(328f, frame.W, 0.01f);
            Assert.AreEqual(338f, frame.H, 0.01f);
            for (int i = 0; i < LaundryLayout.Baskets; i++)
            {
                Assert.IsTrue(frame.Overlaps(layout.BasketFrame(i)) == (i == 0));
                Assert.IsFalse(layout.BasketFrame(i).Overlaps(layout.BasketLabel(i)));
            }
            Assert.AreEqual(layout.BasketMiddle(1).X, layout.BasketFrame(1).X + layout.BasketFrame(1).W / 2f, 0.01f);
        }

        [Test]
        public void TheShirtsInABasket_SitOnItsRim_TiltedApart()
        {
            var layout = new LaundryLayout(1080f, 2400f);
            Assert.AreEqual(150f, layout.BasketPiece(0, 0).X, 0.01f);
            Assert.AreEqual(1790f, layout.BasketPiece(0, 0).Y, 0.01f);
            Assert.AreEqual(934f, layout.BasketPiece(2, 1).X, 0.01f);
            Assert.AreEqual(1784f, layout.BasketPiece(2, 1).Y, 0.01f);
            Assert.Less(LaundryLayout.BasketPieceTurn(0) * LaundryLayout.BasketPieceTurn(1), 0f, "one leans each way");
        }
    }
}
