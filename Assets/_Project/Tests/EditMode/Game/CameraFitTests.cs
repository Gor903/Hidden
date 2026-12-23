using System;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class CameraFitTests
    {
        const float LevelWidth = 12f;
        const float LevelHeight = 15f;
        const float Top = 0.08f;
        const float Eps = 1e-3f;

        [TestCase(9f / 16f)]
        [TestCase(9f / 20f)]
        [TestCase(9f / 21f)]
        [TestCase(3f / 4f)]
        [TestCase(2f)]
        public void WholeLevel_IsVisible_BelowTheTopBar(float aspect)
        {
            CameraFrame f = CameraFit.Compute(LevelWidth, LevelHeight, aspect, Top);

            float halfWidth = f.OrthographicSize * aspect;
            float worldTop = f.CenterY + f.OrthographicSize - 2f * f.OrthographicSize * Top;
            float bottom = f.CenterY - f.OrthographicSize;
            Assert.GreaterOrEqual(0f, f.CenterX - halfWidth - Eps, "left edge cut off");
            Assert.LessOrEqual(LevelWidth, f.CenterX + halfWidth + Eps, "right edge cut off");
            Assert.GreaterOrEqual(0f, bottom - Eps, "bottom edge cut off");
            Assert.LessOrEqual(LevelHeight, worldTop + Eps, "top edge runs under the top bar");
        }

        [Test]
        public void Portrait9x16_IsLimitedByWidth_AndCentred()
        {
            float aspect = 9f / 16f;
            CameraFrame f = CameraFit.Compute(LevelWidth, LevelHeight, aspect, Top);

            Assert.AreEqual(LevelWidth, 2f * f.OrthographicSize * aspect, Eps, "the level should fill the screen width");
            Assert.AreEqual(LevelWidth / 2f, f.CenterX, Eps);
            float worldTop = f.CenterY + f.OrthographicSize - 2f * f.OrthographicSize * Top;
            float bottom = f.CenterY - f.OrthographicSize;
            Assert.AreEqual(LevelHeight / 2f, (bottom + worldTop) / 2f, Eps, "the level should sit in the middle of the space below the bar");
        }

        [Test]
        public void WideScreen_IsLimitedByHeight()
        {
            CameraFrame f = CameraFit.Compute(LevelWidth, LevelHeight, 2f, Top);

            Assert.AreEqual(LevelHeight, 2f * f.OrthographicSize * (1f - Top), Eps);
        }

        [Test]
        public void NonsenseInput_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFit.Compute(LevelWidth, LevelHeight, 0f, Top));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFit.Compute(0f, LevelHeight, 0.5f, Top));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFit.Compute(LevelWidth, LevelHeight, 0.5f, 1f));
        }
    }
}
