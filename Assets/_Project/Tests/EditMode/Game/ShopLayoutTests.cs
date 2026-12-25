using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class ShopLayoutTests
    {
        const float Eps = 0.01f;
        const int MostCards = 6;
        const int FiveTabs = 5;

        // Width, height, tabs: the concept's phone, an old short one, a tall one, a tablet and a small canvas, each with a tab to spare.
        static readonly object[] Screens = new[] { (1080f, 2400f), (1080f, 1920f), (1080f, 2640f), (1600f, 2560f), (966f, 2147f) }
            .SelectMany(s => new[] { ShopTab.All.Count, FiveTabs }.Select(tabs => (object)new object[] { s.Item1, s.Item2, tabs })).ToArray();

        static void AssertBox(float x, float y, float w, float h, Box box, string name)
        {
            Assert.AreEqual(x, box.X, Eps, name + " x");
            Assert.AreEqual(y, box.Y, Eps, name + " y");
            Assert.AreEqual(w, box.W, Eps, name + " width");
            Assert.AreEqual(h, box.H, Eps, name + " height");
        }

        [Test]
        public void AtTheConceptSize_ItMatchesTheConcept()
        {
            var l = new ShopLayout(1080f, 2400f, 4);

            Assert.AreEqual(1f, l.Unit, Eps);
            AssertBox(0, 0, 1080, 192, l.Header, "header");
            AssertBox(330, 40, 702, 92, l.Message, "message");
            AssertBox(0, 192, 1080, 860, l.Preview, "preview");
            AssertBox(0, 1052, 1080, 124, l.TabBar, "tab bar");
            AssertBox(270, 1052, 270, 124, l.Tab(1), "tab");
            AssertBox(40, 1208, 952 / 3f, 374, l.Card(0), "first card");
            AssertBox(40 + 952 / 3f + 24, 1606, 952 / 3f, 374, l.Card(4), "fifth card");
            AssertBox(40, 2112, 1000, 148, l.Button, "button");
            Assert.AreEqual(8f, l.ArtUnit, Eps);
            // The crate's top left corner and the figure's feet, in the preview's own coordinates.
            AssertBox(540 + 28 * 8, 60 * 8, 31 * 8, 6 * 8, l.Art(28, -2, 59, 4), "crate top");
            AssertBox(36, 192 + 720, 96, 96, l.TurnLeft, "left arrow");
            AssertBox(1080 - 132, 192 + 720, 96, 96, l.TurnRight, "right arrow");
        }

        [TestCaseSource(nameof(Screens))]
        public void Bands_StackWithoutGapsOrOverlaps_AndSpanTheWidth(float width, float height, int tabs)
        {
            var l = new ShopLayout(width, height, tabs);
            Box[] bands = { l.Header, l.Preview, l.TabBar, l.Grid, l.Bottom };

            float y = 0f;
            foreach (Box band in bands)
            {
                AssertBox(0f, y, width, band.H, band, "band");
                Assert.Greater(band.H, 0f);
                y += band.H;
            }
            Assert.AreEqual(height, y, Eps);
        }

        static List<(string Name, Box Box)> TapAreas(ShopLayout l, int tabs)
        {
            var areas = new List<(string, Box)> { ("back", l.BackTap), ("turn left", l.TurnLeftTap), ("turn right", l.TurnRightTap), ("button", l.Button), ("restore", l.RestoreTap) };
            for (int i = 0; i < tabs; i++) areas.Add(("tab " + i, l.Tab(i)));
            for (int i = 0; i < MostCards; i++) areas.Add(("card " + i, l.Card(i)));
            return areas;
        }

        [TestCaseSource(nameof(Screens))]
        public void TapAreas_AreBigEnough_OnScreen_AndApart(float width, float height, int tabs)
        {
            var l = new ShopLayout(width, height, tabs);
            List<(string Name, Box Box)> areas = TapAreas(l, tabs);

            for (int i = 0; i < areas.Count; i++)
            {
                Box a = areas[i].Box;
                Assert.GreaterOrEqual(a.W, l.SmallestTap - Eps, areas[i].Name + " width");
                Assert.GreaterOrEqual(a.H, l.SmallestTap - Eps, areas[i].Name + " height");
                Assert.IsTrue(a.X >= -Eps && a.Y >= -Eps && a.Right <= width + Eps && a.Bottom <= height + Eps, areas[i].Name + " leaves the screen");
                for (int j = i + 1; j < areas.Count; j++) Assert.IsFalse(a.Overlaps(areas[j].Box), areas[i].Name + " overlaps " + areas[j].Name);
            }
        }

        [Test]
        public void TheConceptsPhone_IsNotStretched_ByTheSmallestTap()
        {
            // The canvas scaler gives a 1080x2400 screen fewer, larger units.
            float scale = (float)System.Math.Sqrt(2400f / 1920f);
            var l = new ShopLayout(1080f / scale, 2400f / scale, 4);

            Assert.AreEqual(124f / scale, l.TabBar.H, Eps);
            Assert.AreEqual(860f / scale, l.Preview.H, Eps);
            Assert.AreEqual(120f, new ShopLayout(1080f, 1920f, 4).SmallestTap, Eps);
        }

        [TestCaseSource(nameof(Screens))]
        public void Drawings_StayInTheirBands(float width, float height, int tabs)
        {
            var l = new ShopLayout(width, height, tabs);

            Assert.IsTrue(l.Header.Contains(l.BackIcon) && l.Header.Contains(l.Title) && l.Header.Contains(l.Message), "header");
            Assert.IsFalse(l.Title.Overlaps(l.BackIcon));
            Assert.IsFalse(l.Title.Overlaps(l.Message));
            for (int i = 0; i < MostCards; i++) Assert.IsTrue(l.Grid.Contains(l.Card(i)), "card " + i);
            Assert.IsTrue(l.Bottom.Contains(l.ItemName) && l.Bottom.Contains(l.Note) && l.Bottom.Contains(l.Button) && l.Bottom.Contains(l.RestoreTap), "bottom");
            Assert.IsTrue(l.TurnLeftTap.Contains(l.TurnLeft) && l.TurnRightTap.Contains(l.TurnRight), "arrows");
            Assert.IsFalse(l.ItemName.Overlaps(l.Button));

            // The tallest cap and the soles, in the preview's own coordinates.
            Box figure = l.Art(-18f, -56f, 18f, 31f);
            Assert.GreaterOrEqual(figure.Y, 0f, "the cap is cut off");
            Assert.LessOrEqual(figure.Bottom, l.Preview.H, "the feet are cut off");
        }

        [TestCaseSource(nameof(Screens))]
        public void ACard_HoldsItsPictureAndTwoLines(float width, float height, int tabs)
        {
            var l = new ShopLayout(width, height, tabs);
            var card = new Box(0f, 0f, l.Card(0).W, l.Card(0).H);

            Assert.IsTrue(card.Contains(l.CardPicture) && card.Contains(l.CardName) && card.Contains(l.CardPrice) && card.Contains(l.CardTag));
            Assert.LessOrEqual(l.CardPicture.Bottom, l.CardName.Y + Eps);
            Assert.LessOrEqual(l.CardName.Bottom, l.CardPrice.Y + Eps);
        }

        [Test]
        public void SpareHeight_GoesToThePreview()
        {
            var concept = new ShopLayout(1080f, 2400f, 4);
            var tall = new ShopLayout(1080f, 2640f, 4);

            Assert.AreEqual(concept.Preview.H + 240f, tall.Preview.H, Eps);
            Assert.AreEqual(concept.Card(0).H, tall.Card(0).H, Eps);
        }
    }
}
