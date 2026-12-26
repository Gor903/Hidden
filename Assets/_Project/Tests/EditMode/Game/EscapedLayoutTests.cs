using System.Collections.Generic;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class EscapedLayoutTests
    {
        const float Eps = 0.01f;
        const int Rows = 5;

        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new EscapedLayout(1080f, 2400f);
            Assert.AreEqual(1f, layout.Unit, Eps);
            Assert.AreEqual(192f, layout.Header.H, Eps);
            Assert.AreEqual(1080f, layout.Header.W, Eps);
            Assert.AreEqual(192f, layout.Stage.Y, Eps);
            Assert.AreEqual(760f, layout.Stage.H, Eps);
            Assert.AreEqual(800f, layout.Grass.Y, Eps);
            Assert.AreEqual(952f, layout.Grass.Bottom, Eps);
            Assert.AreEqual(560f, layout.FigureFeet.X, Eps);
            Assert.AreEqual(880f, layout.FigureFeet.Y, Eps);
            Assert.AreEqual(7.4f, layout.FigureUnit, Eps);
            Assert.AreEqual(560f, layout.Spot.X + layout.Spot.W / 2f, Eps);
            Assert.AreEqual(880f, layout.SpotCore.Y + layout.SpotCore.H / 2f, Eps);
            Assert.AreEqual(1000f, layout.Heading.Y, Eps);
            Assert.AreEqual(1074f, layout.Row(0).Y, Eps);
            Assert.AreEqual(48f, layout.Row(0).X, Eps);
            Assert.AreEqual(layout.Title.X, layout.Row(0).X, Eps);
            Assert.AreEqual(layout.Balance.Right, layout.Row(0).Right, Eps);
            Assert.AreEqual(984f, layout.Row(0).W, Eps);
            Assert.AreEqual(122f, layout.Row(0).H, Eps);
            Assert.AreEqual(1626f, layout.Row(4).Y, Eps);
            Assert.AreEqual(layout.Row(Rows).Y, layout.Total(Rows).Y, Eps);
            Assert.AreEqual(1764f, layout.Total(Rows).Y, Eps);
            Assert.AreEqual(1074f, layout.Nothing.Y, Eps);
            Assert.AreEqual(2184f, layout.Back.Y, Eps);
            Assert.AreEqual(2330f, layout.Back.Bottom, Eps);
            Assert.AreEqual(984f, layout.Back.W, Eps);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void TheExtraLine_StandsUnderTheTotal_AndEndsAboveBack(float width, float height)
        {
            var layout = new EscapedLayout(width, height);
            Box also = layout.Also(Rows);

            Assert.GreaterOrEqual(also.Y, layout.Total(Rows).Bottom - Eps);
            Assert.LessOrEqual(also.Bottom, layout.Back.Y + Eps);
            Assert.IsTrue(also.X >= -Eps && also.Right <= width + Eps, "inside the screen's width");
            Assert.AreEqual(layout.Row(0).X, also.X, Eps);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new EscapedLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Stage, layout.Heading, layout.Total(Rows), layout.Back };
            for (int i = 0; i < Rows; i++) boxes.Add(layout.Row(i));
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(boxes[i].X >= -Eps && boxes[i].Y >= -Eps && boxes[i].Right <= width + Eps && boxes[i].Bottom <= height + Eps, "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(Overlap(boxes[i], boxes[j]), i + " over " + j);
            }
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + Eps);
            Assert.IsTrue(layout.Nothing.Y >= layout.Heading.Bottom - Eps && layout.Nothing.Bottom <= layout.Back.Y + Eps);
        }

        [Test]
        public void ThePiecesOfARow_StayInside_AndTheIconIsSquare()
        {
            var layout = new EscapedLayout(1080f, 2400f);
            Box row = layout.Row(0);
            foreach (Box part in new[] { layout.RowIcon, layout.RowText, layout.RowAmount })
                Assert.IsTrue(part.X >= 0f && part.Y >= 0f && part.Right <= row.W + Eps && part.Bottom <= row.H + Eps);
            Assert.AreEqual(layout.RowIcon.W, layout.RowIcon.H, Eps);
            Assert.LessOrEqual(layout.RowIcon.Right, layout.RowText.X);
            Assert.LessOrEqual(layout.RowText.Right, layout.RowAmount.X);
            Assert.AreEqual(66f, layout.RowHeart.W, Eps);
            Assert.AreEqual(layout.RowIcon.X + layout.RowIcon.W / 2f, layout.RowHeart.X + layout.RowHeart.W / 2f, Eps);
            Assert.AreEqual(row.H / 2f, layout.RowHeart.Y + layout.RowHeart.H / 2f, Eps);
            Assert.AreEqual(row.W - 30f, layout.RowAmount.Right, Eps);
        }

        static bool Overlap(Box a, Box b) => a.X < b.Right - Eps && b.X < a.Right - Eps && a.Y < b.Bottom - Eps && b.Y < a.Bottom - Eps;
    }
}
