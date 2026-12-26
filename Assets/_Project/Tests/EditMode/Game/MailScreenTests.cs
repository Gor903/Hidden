using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class MailScreenTests
    {
        const float GlideSeconds = 5f;
        const float Eps = 1f;

        MailScreen screen;
        MailSort mail;

        void Open()
        {
            screen = (MailScreen)JobStage.Open(JobCatalogue.MailRoom);
            mail = (MailSort)screen.Running;
        }

        Vector2 Top => JobHands.Middle(screen.Layout.Letter(0));

        Vector2 Hole(int i) => JobHands.Middle(screen.Layout.Hole(i));

        [Test]
        public void TheRightHole_TakesTheLetter_AndTheNextOneComesUp()
        {
            Open();
            int hole = mail.At(0);
            Assert.AreEqual(Strings.Get(Strings.Key.MailLetter, hole + 1), screen.Address, "the number on the letter is the hole's");
            Assert.IsFalse(screen.PostedShown(hole));

            JobHands.Play(screen);

            Assert.AreEqual("Sent 1 of 12", screen.CountText);
            Assert.IsTrue(screen.PostedShown(hole));
            Assert.AreEqual(Strings.Get(Strings.Key.MailLetter, mail.At(0) + 1), screen.Address);
            screen.Step(GlideSeconds);
            Assert.AreEqual(Top.y, screen.LetterPosition(0).y, Eps);
        }

        [Test]
        public void TheWrongHole_OrTheFloor_SendsItBack()
        {
            Open();
            int hole = mail.At(0);
            foreach (Vector2 at in new[] { Hole((hole + 1) % MailSort.Holes), new Vector2(Top.x, screen.Layout.Ledge.Bottom + 5f) })
            {
                Assert.IsTrue(screen.Grab(Top));
                screen.Drag(at);
                screen.Release(at);
                Assert.AreEqual(0, mail.Count);
                Assert.AreEqual(hole, mail.At(0));
                screen.Step(GlideSeconds);
                Assert.AreEqual(Top.x, screen.LetterPosition(0).x, Eps);
                Assert.AreEqual(Top.y, screen.LetterPosition(0).y, Eps);
            }
        }

        [Test]
        public void TheDashedFrame_StandsOnlyRoundTheHoleUnderTheLetter()
        {
            Open();
            Assert.AreEqual(DropFrame.None, screen.FramedHole);
            Assert.IsTrue(screen.Grab(Top));
            Assert.AreEqual(DropFrame.None, screen.FramedHole);
            screen.Drag(Hole(7));
            Assert.AreEqual(7, screen.FramedHole);
            screen.DropHeld();
            Assert.AreEqual(DropFrame.None, screen.FramedHole);
        }

        [Test]
        public void AGrabbedLetter_IsTurnedAtOnce_NotOnlyOnceItMoves()
        {
            Open();
            Assert.IsTrue(screen.Grab(Top));
            Assert.AreEqual(MailLayout.HeldTurnDegrees, Mathf.DeltaAngle(0f, screen.transform.Find("SafeArea/Letter0").localEulerAngles.z), Eps);
        }

        [Test]
        public void ThePile_ShrinksAtTheEnd()
        {
            Open();
            JobHands.PlayTo(screen, mail.Total - 1);
            int shown = 0;
            for (int place = 0; place < MailLayout.Pile; place++)
                if (screen.transform.Find("SafeArea/Letter" + place).gameObject.activeSelf) shown++;
            Assert.AreEqual(1, shown);
        }
    }
}
