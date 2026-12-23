using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class FloatingStickTests
    {
        static readonly StealthConfig Config = new StealthConfig();
        static readonly Vec2 Screen = new Vec2(1000f, 2000f);
        static readonly Vec2 Thumb = new Vec2(600f, 400f);
        const float Radius = 180f;

        static FloatingStick Pressed()
        {
            var stick = new FloatingStick(Config.stick);
            Assert.IsTrue(stick.Press(Thumb, Screen));
            return stick;
        }

        static void AssertValue(FloatingStick stick, float x, float y)
        {
            Assert.AreEqual(x, stick.Value.X, 1e-4f);
            Assert.AreEqual(y, stick.Value.Y, 1e-4f);
        }

        [Test]
        public void Press_InTheThumbZone_CentresUnderTheThumb()
        {
            FloatingStick stick = Pressed();
            Assert.IsTrue(stick.Active);
            Assert.AreEqual(Thumb.X, stick.Origin.X);
            Assert.AreEqual(Thumb.Y, stick.Origin.Y);
            AssertValue(stick, 0f, 0f);
        }

        [TestCase(999f, true)]
        [TestCase(1001f, false)]
        [TestCase(1900f, false)]
        public void Press_OnlyCountsInTheLowerHalf(float y, bool taken)
        {
            var stick = new FloatingStick(Config.stick);
            Assert.AreEqual(taken, stick.Press(new Vec2(500f, y), Screen));
            Assert.AreEqual(taken, stick.Active);
            stick.Drag(new Vec2(900f, y));
            Assert.AreEqual(taken, stick.Value.Length > 0f);
        }

        [Test]
        public void Drag_IsAFractionOfTheRadius()
        {
            FloatingStick stick = Pressed();
            stick.Drag(Thumb + new Vec2(Radius * 0.5f, 0f));
            AssertValue(stick, 0.5f, 0f);
            stick.Drag(Thumb + new Vec2(0f, -Radius * 0.25f));
            AssertValue(stick, 0f, -0.25f);
        }

        [Test]
        public void Drag_BeyondTheRadius_IsClamped_KeepingItsDirection()
        {
            FloatingStick stick = Pressed();
            stick.Drag(Thumb + new Vec2(Radius * 3f, Radius * 4f));
            AssertValue(stick, 0.6f, 0.8f);
        }

        [Test]
        public void Drag_MayLeaveTheThumbZone()
        {
            FloatingStick stick = Pressed();
            stick.Drag(new Vec2(Thumb.X, 1500f));
            AssertValue(stick, 0f, 1f);
        }

        [TestCase(0.05f, Stance.Still)]
        [TestCase(0.2f, Stance.Sneak)]
        [TestCase(0.5f, Stance.Walk)]
        [TestCase(0.9f, Stance.Run)]
        public void PushDistance_SelectsTheStance(float push, Stance stance)
        {
            FloatingStick stick = Pressed();
            stick.Drag(Thumb + new Vec2(0f, Radius * push));
            Assert.AreEqual(stance, MoveModel.StanceOf(stick.Value.Length, Config.move));
        }

        [Test]
        public void Release_StopsAndTheNextPressRecentres()
        {
            FloatingStick stick = Pressed();
            stick.Drag(Thumb + new Vec2(Radius, 0f));
            stick.Release();
            Assert.IsFalse(stick.Active);
            AssertValue(stick, 0f, 0f);
            stick.Drag(Thumb + new Vec2(Radius, 0f));
            AssertValue(stick, 0f, 0f);

            Assert.IsTrue(stick.Press(new Vec2(200f, 300f), Screen));
            Assert.AreEqual(200f, stick.Origin.X);
            AssertValue(stick, 0f, 0f);
        }

        [Test]
        public void ASecondPress_WhileHeld_IsIgnored()
        {
            FloatingStick stick = Pressed();
            stick.Drag(Thumb + new Vec2(Radius, 0f));
            Assert.IsFalse(stick.Press(new Vec2(200f, 300f), Screen));
            Assert.AreEqual(Thumb.X, stick.Origin.X);
            AssertValue(stick, 1f, 0f);
        }

        [Test]
        public void TheRadius_FollowsTheScreenWidth()
        {
            var stick = new FloatingStick(Config.stick);
            stick.Press(Thumb, new Vec2(2000f, 2000f));
            stick.Drag(Thumb + new Vec2(Radius, 0f));
            AssertValue(stick, 0.5f, 0f);
        }
    }
}
