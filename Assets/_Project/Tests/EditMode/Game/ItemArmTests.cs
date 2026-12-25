using System;
using Hidden.Core;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // The arm that uses an item and the item in its hand.
    public class ItemArmTests
    {
        const float Tick = 1f / 60f;
        const float Eps = 1e-2f;
        static readonly AnimConfig Config = new AnimConfig();
        static readonly KitItem[] Tapped = { KitItem.Gun, KitItem.Shock, KitItem.Knife };

        static void Run(ItemArm arm, float seconds)
        {
            for (float t = 0f; t < seconds; t += Tick) arm.Tick(Tick);
        }

        static float Arm(ItemArm arm, Facing4 facing, float degrees) => arm.Over(FigurePose.Neutral, facing, degrees).NearArm;

        static PartPlacement NearArm(float degrees, Facing4 facing)
        {
            var body = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(FigurePose.Neutral.With(nearArm: degrees), facing, Config, body);
            return body[(int)FigurePart.NearArm];
        }

        [Test]
        public void WithNoGesture_ThePoseIsUntouched()
        {
            var arm = new ItemArm(Config);
            arm.Tick(Tick);
            Assert.AreEqual(33f, arm.Over(FigurePose.Neutral.With(nearArm: 33f), Facing4.Left, 180f).NearArm);
            Assert.IsFalse(arm.Holds || arm.Turns);
        }

        [Test]
        public void AnAim_StaysUp_ThenTheThrowSwingsForward_AndEnds()
        {
            var arm = new ItemArm(Config);
            for (int i = 0; i < 300; i++)
            {
                arm.Start(ItemGesture.Aim);
                arm.Tick(Tick);
            }
            Assert.AreEqual(Config.armBackDegrees, Arm(arm, Facing4.Right, 0f), Eps);
            Assert.IsTrue(arm.Holds && arm.Turns);

            arm.Start(ItemGesture.Throw);
            Assert.IsFalse(arm.Holds, "it is in the air now");
            Run(arm, Config.throwSeconds);
            Assert.AreEqual(Config.armThrownDegrees, Arm(arm, Facing4.Right, 0f), 15f);
            arm.StopAiming();
            Assert.AreEqual(ItemGesture.Throw, arm.Gesture, "a throw is no longer called off");
            Run(arm, Config.armOutSeconds + 2f * Tick);
            Assert.AreEqual(ItemGesture.None, arm.Gesture);
        }

        [Test]
        public void ACancelledAim_PutsTheItemAway()
        {
            var arm = new ItemArm(Config);
            arm.Start(ItemGesture.Aim);
            Run(arm, 1f);
            arm.StopAiming();
            Assert.IsFalse(arm.Holds);
            Assert.AreEqual(1f, arm.Weight, Eps, "from where it was");
            Run(arm, Config.armOutSeconds + 2f * Tick);
            Assert.AreEqual(ItemGesture.None, arm.Gesture);
        }

        [TestCase(Facing4.Right, 0f, 90f)]
        [TestCase(Facing4.Right, 30f, 120f)]
        [TestCase(Facing4.Left, 150f, 120f)]
        [TestCase(Facing4.Left, 180f, 90f)]
        public void Pointing_IsThereAtOnce_AlongTheExactDirection(Facing4 facing, float degrees, float expected)
        {
            var arm = new ItemArm(Config);
            arm.Start(ItemGesture.Point);
            Assert.AreEqual(expected, Arm(arm, facing, degrees), Eps);
        }

        [Test]
        public void TheJammer_IsHeldUp_WithoutTurningHim_AndPutAway()
        {
            var arm = new ItemArm(Config);
            arm.Start(ItemGesture.Press);
            Run(arm, Config.armHoldSeconds / 2f);
            Assert.AreEqual(Config.armPressDegrees, Arm(arm, Facing4.Front, -90f), Eps);
            Assert.IsTrue(arm.Holds);
            Assert.IsFalse(arm.Turns);
            Run(arm, Config.armHoldSeconds + Config.armOutSeconds);
            Assert.AreEqual(ItemGesture.None, arm.Gesture);
        }

        [Test]
        public void Reaching_TurnsHim_HoldsNothing_AndEnds()
        {
            var arm = new ItemArm(Config);
            arm.Start(ItemGesture.Reach);
            Run(arm, Config.armHoldSeconds / 2f);
            Assert.AreEqual(90f, Arm(arm, Facing4.Right, 0f), Eps, "it points where he faces, like a point");
            Assert.AreEqual(Config.armTowardDegrees, Arm(arm, Facing4.Front, -90f), Eps);
            Assert.IsTrue(arm.Turns);
            Assert.IsFalse(arm.Holds, "there is nothing in the hand");
            Run(arm, Config.armHoldSeconds + Config.armOutSeconds);
            Assert.AreEqual(ItemGesture.None, arm.Gesture);
            Assert.AreEqual(FigurePose.Neutral.NearArm, Arm(arm, Facing4.Right, 0f), Eps);
        }

        [TestCase(Facing4.Right, 1f, 0f)]
        [TestCase(Facing4.Left, -1f, 0f)]
        [TestCase(Facing4.Front, 0f, -1f)]
        [TestCase(Facing4.Back, 0f, 1f)]
        public void TheItem_PointsWhereHeDoes(Facing4 facing, float x, float y)
        {
            var arm = new ItemArm(Config);
            arm.Start(ItemGesture.Point);
            PartPlacement near = NearArm(Arm(arm, facing, FacingPicker.Centre(facing)), facing);
            foreach (KitItem item in Tapped)
            {
                PartPlacement held = HandRig.Place(item, near);
                HandRig.Tip(item, held, out float tipX, out float tipY);
                float dx = tipX - near.X;
                float dy = tipY - near.Y;
                float along = (dx * x + dy * y) / (float)Math.Sqrt(dx * dx + dy * dy);
                Assert.Greater(along, 0.85f, item + " " + facing);
                Assert.AreEqual(HandRig.ItemScale, Math.Abs(held.ScaleY), Eps, "a foreshortened arm does not squash it");
            }
        }

        [Test]
        public void TheGun_IsNeverUpsideDown_FromTheSide()
        {
            foreach (Facing4 facing in new[] { Facing4.Left, Facing4.Right })
            {
                PartPlacement near = NearArm(90f, facing);
                HandRig.Tip(KitItem.Gun, HandRig.Place(KitItem.Gun, near), out _, out float muzzle);
                Assert.Greater(muzzle, near.Y, "the barrel is above the hand, " + facing);
            }
        }

        [Test]
        public void NothingAllocates()
        {
            var arm = new ItemArm(Config);
            PartPlacement near = NearArm(90f, Facing4.Left);
            float sink = 0f;
            Action use = () =>
            {
                arm.Start(ItemGesture.Point);
                arm.Tick(Tick);
                sink += arm.Over(FigurePose.Neutral, Facing4.Left, 170f).NearArm;
                PartPlacement held = HandRig.Place(KitItem.Gun, near);
                HandRig.Tip(KitItem.Gun, held, out float x, out _);
                sink += x;
            };
            use();
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++) use();
            }));
            Assert.AreNotEqual(float.NaN, sink);
        }
    }
}
