using System.Collections.Generic;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class GiftLayoutTests
    {
        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new GiftLayout(1080f, 2400f);
            Assert.AreEqual(1120f, layout.Floor.Bottom, 0.01f);
            Assert.AreEqual(1322f, layout.Card(0).Y, 0.01f);
            Assert.AreEqual(1032f, layout.Card(6).Right, 0.01f);
            Assert.AreEqual(1630f, layout.Take.Y, 0.01f);
            Assert.AreEqual(1776f, layout.Take.Bottom, 0.01f);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new GiftLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Wall, layout.Skirting, layout.Floor, layout.Headline, layout.Sub, layout.Take, layout.Connect, layout.Note };
            for (int i = 0; i < GiftLayout.Cards; i++) boxes.Add(layout.Card(i));
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(new Box(0f, 0f, width, height).Contains(boxes[i]), "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), i + " over " + j);
            }
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + 0.01f);
            Assert.LessOrEqual(layout.BackTap.X, layout.BackIcon.X);

            var card = new Box(0f, 0f, layout.Card(0).W, layout.Card(0).H);
            Assert.IsTrue(card.Contains(layout.CardInside));
            Assert.IsTrue(layout.CardInside.Contains(layout.CardName));
            Assert.IsTrue(layout.CardInside.Contains(layout.CardWorth));
            Assert.IsFalse(layout.CardName.Overlaps(layout.CardWorth));
            Assert.IsTrue(new Box(0f, 0f, layout.Connect.W, layout.Connect.H).Contains(layout.ConnectText));
            Assert.IsFalse(layout.ConnectText.Overlaps(layout.ConnectDot));
        }
    }
}
