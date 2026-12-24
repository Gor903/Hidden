using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class FacingPickerTests
    {
        const float Hysteresis = 10f;

        [Test]
        public void Pick_JitterAround45_NeverFlips()
        {
            Facing4 now = FacingPicker.Nearest(40f);
            Assert.AreEqual(Facing4.Right, now);
            for (int i = 0; i < 200; i++)
            {
                float degrees = 45f + (i % 2 == 0 ? 3f : -3f);
                now = FacingPicker.Pick(now, degrees, Hysteresis);
                Assert.AreEqual(Facing4.Right, now, "flipped at step " + i);
            }
        }

        [Test]
        public void Pick_PastTheBand_Switches()
        {
            Assert.AreEqual(Facing4.Back, FacingPicker.Pick(Facing4.Right, 56f, Hysteresis));
            Assert.AreEqual(Facing4.Right, FacingPicker.Pick(Facing4.Right, 54f, Hysteresis));
            Assert.AreEqual(Facing4.Front, FacingPicker.Pick(Facing4.Left, -100f, Hysteresis));
        }

        [Test]
        public void Pick_AcrossThe180Seam()
        {
            Assert.AreEqual(Facing4.Left, FacingPicker.Pick(Facing4.Left, -170f, Hysteresis));
            Assert.AreEqual(Facing4.Left, FacingPicker.Pick(Facing4.Left, 179f, Hysteresis));
            Assert.AreEqual(Facing4.Left, FacingPicker.Pick(Facing4.Left, -130f, Hysteresis), "-130 is 50 degrees from 180 across the seam");
            Assert.AreEqual(Facing4.Left, FacingPicker.Nearest(-179f));
            Assert.AreEqual(Facing4.Right, FacingPicker.Nearest(-10f));
        }

        [Test]
        public void Raise_IsUpForBothSides()
        {
            Assert.AreEqual(20f, FacingPicker.Raise(Facing4.Right, 20f), 1e-4f);
            Assert.AreEqual(20f, FacingPicker.Raise(Facing4.Left, 160f), 1e-4f);
            Assert.AreEqual(-20f, FacingPicker.Raise(Facing4.Left, -160f), 1e-4f);
            Assert.AreEqual(0f, FacingPicker.Raise(Facing4.Back, 70f), 1e-4f);
            Assert.AreEqual(0f, FacingPicker.Raise(Facing4.Front, -70f), 1e-4f);
        }
    }
}
