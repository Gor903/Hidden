using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hidden.Tests.Game
{
    // Simulated fingers against the real input component, one Poll per game frame.
    public class StickInputTests : InputTestFixture
    {
        const int Width = 1000;
        const int Height = 2000;
        const int Thumb = 1;
        const int Other = 2;

        static readonly Vector2 Low = new Vector2(500f, 500f);
        static readonly Vector2 LowAside = new Vector2(800f, 300f);
        static readonly Vector2 High = new Vector2(500f, 1500f);
        static readonly Vector2 Push = new Vector2(0f, 100f);

        GameObject host;
        StickInput input;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
            host = new GameObject("Input");
            input = host.AddComponent<StickInput>();
            var serialized = new SerializedObject(input);
            serialized.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(host);
            base.TearDown();
        }

        Vec2 Poll(bool acceptPress = true) => input.Poll(Width, Height, acceptPress);

        [Test]
        public void Thumb_DrivesTheStick_AndLettingGoStopsIt()
        {
            BeginTouch(Thumb, Low);
            Poll();
            MoveTouch(Thumb, Low + Push);
            Assert.Greater(Poll().Y, 0f);

            EndTouch(Thumb, Low + Push);
            Assert.AreEqual(0f, Poll().Length);
            Assert.IsFalse(input.Stick.Active);
        }

        [Test]
        public void LiftingTheThumb_WithAnotherFingerDown_StopsTheStick()
        {
            BeginTouch(Thumb, Low);
            Poll();
            MoveTouch(Thumb, Low + Push);
            Poll();
            BeginTouch(Other, LowAside);
            Poll();

            EndTouch(Thumb, Low + Push);

            Assert.AreEqual(0f, Poll().Length);
            Assert.IsFalse(input.Stick.Active);
        }

        [Test]
        public void AFingerRestingAboveTheThumbZone_DoesNotBlockTheThumb()
        {
            BeginTouch(Other, High);
            Poll();

            BeginTouch(Thumb, Low);
            Poll();
            MoveTouch(Thumb, Low + Push);

            Assert.Greater(Poll().Y, 0f);
        }

        [Test]
        public void ASecondFinger_DoesNotSteerTheStick()
        {
            BeginTouch(Thumb, Low);
            Poll();
            MoveTouch(Thumb, Low + Push);
            Vec2 before = Poll();

            BeginTouch(Other, LowAside);
            Poll();
            MoveTouch(Other, LowAside - Push);

            Assert.AreEqual(before.X, Poll().X, 1e-4f);
            Assert.AreEqual(before.Y, Poll().Y, 1e-4f);
        }

        [Test]
        public void AFingerHeldThroughCancel_MustLiftBeforeItCanPressAgain()
        {
            BeginTouch(Thumb, Low);
            Poll();
            input.Cancel();
            MoveTouch(Thumb, Low + Push);
            Poll();
            Assert.IsFalse(input.Stick.Active);

            EndTouch(Thumb, Low + Push);
            Poll();
            BeginTouch(Other, Low);
            Poll();
            Assert.IsTrue(input.Stick.Active);
        }

        [Test]
        public void NoPressIsAcceptedOnceTheAttemptIsOver()
        {
            BeginTouch(Thumb, Low);
            Poll(acceptPress: false);
            Assert.IsFalse(input.Stick.Active);

            Poll();
            Assert.IsFalse(input.Stick.Active, "a finger put down on the panel must not start the next attempt's stick");
        }

        [Test]
        public void AFingerOnAnItemButton_NeverStartsTheStick_AndAnotherFingerStillCan()
        {
            KitPad pad = KitInputTests.PadWithBottle(LowAside);
            BeginTouch(Other, LowAside);
            input.Poll(Width, Height, true, pad);
            MoveTouch(Other, Low);
            input.Poll(Width, Height, true, pad);
            Assert.IsFalse(input.Stick.Active);

            BeginTouch(Thumb, Low);
            input.Poll(Width, Height, true, pad);
            MoveTouch(Thumb, Low + Push);
            Assert.Greater(input.Poll(Width, Height, true, pad).Y, 0f);
        }

        [Test]
        public void APressOnTheBottomButtons_NeverStartsTheStick()
        {
            const float deadHeight = 300f;
            BeginTouch(Other, new Vector2(500f, 200f));
            input.Poll(Width, Height, true, null, deadHeight);
            Assert.IsFalse(input.Stick.Active, "that is where the home screen's four buttons are");

            BeginTouch(Thumb, new Vector2(500f, 400f));
            input.Poll(Width, Height, true, null, deadHeight);
            Assert.IsTrue(input.Stick.Active, "just above them is the thumb's place again");
        }

        [Test]
        public void AFingerAlreadyDownWhenAScreenCloses_MustLiftBeforeItCanPress()
        {
            BeginTouch(Thumb, Low);

            input.Absorb();
            Poll();
            Assert.IsFalse(input.Stick.Active, "it began on the screen that closed");

            EndTouch(Thumb, Low);
            Poll();
            BeginTouch(Other, Low);
            Poll();
            Assert.IsTrue(input.Stick.Active);
        }

        [Test]
        public void TheMouseHeldDownWhenAScreenCloses_MustLiftBeforeItCanPress()
        {
            InputSystem.RemoveDevice(Touchscreen.current);
            var mouse = InputSystem.AddDevice<Mouse>();
            Set(mouse.position, Low);
            Press(mouse.leftButton);

            input.Absorb();
            Poll();
            Assert.IsFalse(input.Stick.Active);

            Release(mouse.leftButton);
            Poll();
            Press(mouse.leftButton);
            Poll();
            Assert.IsTrue(input.Stick.Active);
        }

        [Test]
        public void Mouse_DrivesTheStick_WhenThereIsNoTouchscreen()
        {
            InputSystem.RemoveDevice(Touchscreen.current);
            var mouse = InputSystem.AddDevice<Mouse>();
            Set(mouse.position, Low);
            Press(mouse.leftButton);
            Poll();
            Set(mouse.position, Low + Push);

            Assert.Greater(Poll().Y, 0f);
        }
    }
}
