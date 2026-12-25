using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class KitButtonsLayoutTests
    {
        const float Eps = 0.01f;

        static float FreeBelow(float width, float height) => CameraFit.Compute(12f, 15f, width / height, 0.08f).ScreenY(0f, height);

        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new KitButtonsLayout(1080f, 2400f, 0f, 0f, FreeBelow(1080f, 2400f));
            Assert.AreEqual(232f, layout.Size, Eps);
            Assert.AreEqual(1080f - 48f - 116f, layout.Centre(1).X, Eps);
            Assert.AreEqual(110f + 116f, layout.Centre(1).Y, Eps);
            Assert.AreEqual(264f, layout.Centre(1).X - layout.Centre(0).X, Eps);
        }

        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1080f, 2400f, 0f, 60f)]
        [TestCase(720f, 1600f, 0f, 0f)]
        [TestCase(1440f, 3120f, 30f, 90f)]
        [TestCase(1600f, 2560f, 0f, 0f)]
        public void Buttons_StayOnScreen_Apart_AndBigEnoughForAThumb(float width, float height, float insetRight, float insetBottom)
        {
            var layout = new KitButtonsLayout(width, height, insetRight, insetBottom, FreeBelow(width, height));
            float radius = layout.Size / 2f;
            Assert.GreaterOrEqual(layout.Size, 120f * width / 1080f - Eps);
            Assert.GreaterOrEqual(layout.Centre(0).X - radius, width * 0.3f);
            Assert.LessOrEqual(layout.Centre(1).X + radius, width - insetRight);
            Assert.GreaterOrEqual(layout.Centre(0).Y - radius, insetBottom);
            Assert.Greater(layout.Centre(1).X - layout.Centre(0).X, layout.Size);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1440f, 3120f)]
        [TestCase(1080f, 2160f)]
        public void OnATallPhone_TheyStayOffTheBoard(float width, float height)
        {
            float free = FreeBelow(width, height);
            var layout = new KitButtonsLayout(width, height, 0f, 0f, free);
            Assert.LessOrEqual(layout.Centre(0).Y + layout.Size / 2f, free);
        }
    }
}
