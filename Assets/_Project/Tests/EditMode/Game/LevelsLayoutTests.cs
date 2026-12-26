using System.Collections.Generic;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class LevelsLayoutTests
    {
        static readonly bool[] FourthNeedsItems = { false, false, false, true };

        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new LevelsLayout(1080f, 2400f, FourthNeedsItems);
            Assert.AreEqual(232f, layout.Card(0).Y, 0.01f);
            Assert.AreEqual(240f, layout.Card(0).H, 0.01f);
            Assert.AreEqual(1040f, layout.Card(0).Right, 0.01f);
            Assert.AreEqual(1030f, layout.Card(3).Y, 0.01f);
            Assert.AreEqual(1520f, layout.Card(3).Bottom, 0.01f);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new LevelsLayout(width, height, FourthNeedsItems);
            var boxes = new List<Box> { layout.Header };
            for (int i = 0; i < FourthNeedsItems.Length; i++) boxes.Add(layout.Card(i));
            Apart(new Box(0f, 0f, width, height), boxes);
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + 0.01f);

            Apart(Own(layout.Card(0)), new List<Box> { layout.Name(0), layout.Line(0), layout.Reward(0, 0), layout.Reward(0, 1), layout.Reward(0, 2), layout.Play(0) });
            var needs = new List<Box> { layout.Name(3), layout.Line(3), layout.Reward(3, 0), layout.Reward(3, 1), layout.Reward(3, 2), layout.Need(0), layout.Need(1) };
            Apart(Own(layout.Card(3)), new List<Box>(needs) { layout.Buy, layout.Earn });
            Apart(Own(layout.Card(3)), new List<Box>(needs) { layout.Play(3) });
            Apart(Own(layout.Need(0)), new List<Box> { layout.NeedIcon, layout.NeedName, layout.NeedOwned });
        }

        [Test]
        public void TheThreeButtons_OnTheConceptsScreen_FillTheRow()
        {
            var layout = new LevelsLayout(1080f, 2400f, FourthNeedsItems);

            Assert.AreEqual(330f, layout.BuyShort.W, 0.01f);
            Assert.AreEqual(285f, layout.EarnShort.W, 0.01f);
            Assert.AreEqual(273f, layout.GetMoney.W, 0.01f);
            Assert.AreEqual(22f, layout.EarnShort.X - layout.BuyShort.Right, 0.01f);
            Assert.AreEqual(22f, layout.GetMoney.X - layout.EarnShort.Right, 0.01f);
            Assert.AreEqual(layout.Play(3).Right, layout.GetMoney.Right, 0.01f);
            Assert.AreEqual(layout.Buy.Y, layout.GetMoney.Y, 0.01f);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void TheThreeButtons_StayInTheCard_AndApart(float width, float height)
        {
            var layout = new LevelsLayout(width, height, FourthNeedsItems);
            var boxes = new List<Box> { layout.Name(3), layout.Line(3), layout.Need(0), layout.Need(1), layout.BuyShort, layout.EarnShort, layout.GetMoney };

            Apart(Own(layout.Card(3)), boxes);
            foreach (Box button in new[] { layout.BuyShort, layout.EarnShort, layout.GetMoney })
                Assert.GreaterOrEqual(button.W, 120f * System.Math.Min(1f, width / 1080f) - 0.01f, "wide enough to tap");
        }

        static Box Own(Box box) => new Box(0f, 0f, box.W, box.H);

        static void Apart(Box parent, List<Box> boxes)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(parent.Contains(boxes[i]), "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), i + " over " + j);
            }
        }
    }
}
