using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class JobsLayoutTests
    {
        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new JobsLayout(1080f, 2400f);
            Assert.AreEqual(304f, layout.Card(0).Y, 0.01f);
            Assert.AreEqual(1040f, layout.Card(1).Right, 0.01f);
            Assert.AreEqual(2234f, layout.Card(7).Bottom, 0.01f);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new JobsLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Sub };
            for (int i = 0; i < JobCatalogue.All.Count; i++) boxes.Add(layout.Card(i));
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(new Box(0f, 0f, width, height).Contains(boxes[i]), "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), i + " over " + j);
            }
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + 0.01f);

            var card = new Box(0f, 0f, layout.Card(0).W, layout.Card(0).H);
            var parts = new[] { layout.Icon, layout.Name, layout.Info, layout.Pay, layout.Work };
            for (int i = 0; i < parts.Length; i++)
            {
                Assert.IsTrue(card.Contains(parts[i]), "part " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(parts[i].Overlaps(parts[j]), "part " + i + " over " + j);
            }
        }

        [Test]
        public void TheWorkLabel_KeepsAMarginAtBothSidesOfItsButton()
        {
            foreach (float scale in new[] { 1f, 0.8f })
            {
                var layout = new JobsLayout(1080f * scale, 2400f * scale);
                Box work = layout.Work;
                Box label = layout.WorkLabel;
                Assert.AreEqual(JobsLayout.WorkMargin * layout.Unit, label.X, 0.01f);
                Assert.AreEqual(work.W - JobsLayout.WorkMargin * layout.Unit, label.Right, 0.01f);
                Assert.AreEqual(work.H, label.H, 0.01f);
            }
        }
    }
}
