using System;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class KitHintLayoutTests
    {
        // A wide guess at the font: the share of its size an average letter and a line take.
        const float LetterWidth = 0.55f;
        const float LineHeight = 1.2f;

        static float FreeBelow(float width, float height) => CameraFit.Compute(12f, 15f, width / height, 0.08f).ScreenY(0f, height);

        static KitHintLayout Lay(float width, float height, float inset, out KitButtonsLayout buttons, bool two)
        {
            float free = FreeBelow(width, height);
            buttons = new KitButtonsLayout(width, height, 0f, inset, free);
            return new KitHintLayout(width, 0f, inset, two ? buttons.Centre(0).X - buttons.Size / 2f : width, free);
        }

        [TestCase(1080f, 2400f, 0f)]
        [TestCase(1080f, 2400f, 60f)]
        [TestCase(1080f, 1920f, 0f)]
        [TestCase(720f, 1600f, 0f)]
        [TestCase(1440f, 3120f, 90f)]
        public void EveryHint_FitsBesideTheButtons_UnderTheBoard_InReadableLetters(float width, float height, float inset)
        {
            KitHintLayout hint = Lay(width, height, inset, out KitButtonsLayout buttons, two: true);
            Assert.GreaterOrEqual(hint.X, 0f);
            Assert.GreaterOrEqual(hint.Y, inset);
            Assert.LessOrEqual(hint.X + hint.W, buttons.Centre(0).X - buttons.Size / 2f);
            Assert.LessOrEqual(hint.Y + hint.H, FreeBelow(width, height));
            Assert.AreEqual(48f, hint.Font * 1080f / width, 0.01f);
            Assert.GreaterOrEqual(hint.SmallestFont * 1080f / width, 36f);

            var hints = new[]
            {
                Strings.Get(Strings.Key.HintSteal, 10, 40), Strings.Get(Strings.Key.HintStealTurns), Strings.Get(Strings.Key.HintLetGo),
                Strings.Get(Strings.Key.HintThrow), Strings.Get(Strings.Key.HintThing, "Old Tom", "letter"),
                Strings.Get(Strings.Key.HintNeedBottle), Strings.Get(Strings.Key.HintNeedJammer),
            };
            foreach (string text in hints)
                Assert.LessOrEqual(Lines(text, hint.W / (hint.Font * LetterWidth)) * hint.Font * LineHeight, hint.H, text);
        }

        [Test]
        public void WithoutButtons_ItTakesTheWholeWidth()
        {
            Assert.Greater(Lay(1080f, 1920f, 0f, out _, two: false).W, 900f);
        }

        // Breaks between words, like the text on screen.
        static int Lines(string text, float letters)
        {
            int lines = 1;
            float used = 0f;
            foreach (string word in text.Split(' '))
            {
                if (used > 0f && used + word.Length > letters)
                {
                    lines++;
                    used = 0f;
                }
                used += word.Length + 1f;
            }
            return Math.Max(1, lines);
        }
    }
}
