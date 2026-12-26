using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // The three screens with a prisoner on the concept's screen and on others.
    public class TalkLayoutTests
    {
        const float Eps = 0.01f;

        [Test]
        public void OnTheConceptsScreen_TheyAreTheConcept()
        {
            var help = new HelpLayout(1080f, 2400f);
            Assert.AreEqual(1120f, help.Floor.Bottom, Eps);
            Assert.AreEqual(910f, help.Skirting.Y, Eps);
            Assert.AreEqual(430f, help.Spot.W, Eps);
            Assert.AreEqual(930f, help.Spot.Y + help.Spot.H / 2f, Eps);
            Assert.AreEqual(1382f, help.Speech.Bottom, Eps);
            Assert.AreEqual(2014f, help.Take.Y, Eps);
            Assert.AreEqual(2184f, help.Later.Y, Eps);

            var loan = new LoanLayout(1080f, 2400f);
            Assert.AreEqual(812f, loan.Skirting.Y, Eps);
            Assert.AreEqual(1016f, loan.Speech.Y, Eps);
            Assert.AreEqual(1032f, loan.Card(2).Right, Eps);
            Assert.AreEqual(2024f, loan.Lend.Y, Eps);
            Assert.AreEqual(2336f, loan.Refuse.Bottom, Eps);

            var outcome = new OutcomeLayout(1080f, 2400f);
            Assert.AreEqual(832f, outcome.Floor.Y, Eps);
            Assert.AreEqual(1012f, outcome.Speech.Y, Eps);
            Assert.AreEqual(1032f, outcome.Gain.Right, Eps);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var help = new HelpLayout(width, height);
            Check(help, width, height, help.Find, help.Pay, help.Take, help.Later);
            AssertInside(help.Find, help.FindIcon, help.FindText);
            AssertInside(help.Pay, help.PayText, help.PayAmount);

            var loan = new LoanLayout(width, height);
            var pieces = new List<Box> { loan.Noticed, loan.Lend, loan.Refuse };
            for (int i = 0; i < Offer.ClueCount; i++) pieces.Add(loan.Clue(i));
            for (int i = 0; i < LoanDef.Cards; i++) pieces.Add(loan.Card(i));
            Check(loan, width, height, pieces.ToArray());
            AssertInside(loan.Clue(0), loan.ClueDot, loan.ClueText);
            AssertInside(loan.Card(0), loan.CardInside);

            var outcome = new OutcomeLayout(width, height);
            Check(outcome, width, height, outcome.Note, outcome.Ok);
            Assert.IsTrue(outcome.Wall.Contains(outcome.Gain));
        }

        static void Check(TalkLayout layout, float width, float height, params Box[] own)
        {
            var boxes = new List<Box> { layout.Header, layout.Wall, layout.Skirting, layout.Floor, layout.Speech };
            boxes.AddRange(own);
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(new Box(-Eps, -Eps, width + 2f * Eps, height + 2f * Eps).Contains(boxes[i]), layout + " box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), layout + ": " + i + " over " + j);
            }
            AssertInside(layout.Speech, layout.SpeechName, layout.SpeechWords);
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + Eps);
            Assert.LessOrEqual(layout.BackTap.X, layout.BackIcon.X);
        }

        // Pieces are measured from their owner's own corner and must not lie on each other.
        static void AssertInside(Box owner, params Box[] pieces)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                Assert.IsTrue(new Box(-Eps, -Eps, owner.W + 2f * Eps, owner.H + 2f * Eps).Contains(pieces[i]), "piece " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(pieces[i].Overlaps(pieces[j]), "piece " + i + " over " + j);
            }
        }
    }
}
