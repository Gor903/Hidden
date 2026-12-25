using System;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class FigureAnimatorTests
    {
        const float Tick = 1f / 60f;
        const float Eps = 1e-3f;
        const float MaxUnitsPerFrame = 12f;
        static readonly AnimConfig Config = new AnimConfig();

        static FigureAnimator Settled(FigureClip clip, bool torch = false, float facing = 0f)
        {
            var a = new FigureAnimator(Config, torch);
            a.Reset(FacingPicker.Nearest(facing));
            for (int i = 0; i < 60; i++) a.Tick(clip, facing, 0f, 0f, Tick);
            return a;
        }

        static float Stride(FigureClip clip) =>
            ClipLibrary.Gait(clip).StrideUnits * Config.figureHeight / FigureRig.StandingHeight;

        [TestCase(FigureClip.Hide)]
        [TestCase(FigureClip.Run)]
        [TestCase(FigureClip.Catch)]
        [TestCase(FigureClip.Escaped)]
        [TestCase(FigureClip.Aim)]
        public void ClipChange_PoseIsContinuous(FigureClip next)
        {
            FigureAnimator a = Settled(FigureClip.Idle);
            FigurePose from = a.Pose;
            a.Tick(next, 0f, 0f, 0f, 0f);
            FigurePose target = ClipLibrary.Evaluate(next, 0f, 0f, true, Config);
            float perTick = Tick / Config.poseBlendSeconds;
            FigurePose before = a.Pose;

            for (int i = 0; i < 20; i++)
            {
                a.Tick(next, 0f, 0f, 0f, Tick);
                FigurePose now = a.Pose;
                AssertStep(before.NearLeg, now.NearLeg, from.NearLeg, target.NearLeg, perTick, next + " nearLeg");
                AssertStep(before.NearArm, now.NearArm, from.NearArm, target.NearArm, perTick, next + " nearArm");
                AssertStep(before.FarArm, now.FarArm, from.FarArm, target.FarArm, perTick, next + " farArm");
                AssertStep(before.Lean, now.Lean, from.Lean, target.Lean, perTick, next + " lean");
                before = now;
            }
        }

        // The target itself moves (breathing, hops), so the allowance is the blend rate plus a small gait share.
        static void AssertStep(float before, float now, float from, float target, float perTick, string what)
        {
            float allowed = 1.6f * Math.Abs(target - from) * perTick + 0.6f;
            Assert.LessOrEqual(Math.Abs(now - before), allowed, what);
        }

        [Test]
        public void ClipChange_BlendEndsOnTheTarget()
        {
            FigureAnimator a = Settled(FigureClip.Idle);
            for (int i = 0; i < 20; i++) a.Tick(FigureClip.Catch, 0f, 0f, 0f, Tick);
            Assert.AreEqual(25f, a.Pose.NearLeg, Eps);
            Assert.AreEqual(85f, a.Pose.NearArm, Eps);
        }

        [Test]
        public void Tick_ZeroDt_ChangesNothing()
        {
            FigureAnimator a = Settled(FigureClip.Walk);
            a.Tick(FigureClip.Walk, 0f, 1f, 0f, Tick);
            FigurePose pose = a.Pose;
            float phase = a.Phase;
            float hide = a.HideAmount;

            a.Tick(FigureClip.Hide, 90f, 5f, 40f, 0f);
            a.Tick(FigureClip.Hide, 90f, 5f, 40f, -1f);

            Assert.AreEqual(FigureClip.Walk, a.Clip);
            Assert.AreEqual(Facing4.Right, a.Facing);
            Assert.AreEqual(phase, a.Phase);
            Assert.AreEqual(hide, a.HideAmount);
            Assert.AreEqual(pose.NearLeg, a.Pose.NearLeg);
        }

        [Test]
        public void Phase_AdvancesByDistanceOverStride()
        {
            var a = new FigureAnimator(Config, false);
            a.Reset(Facing4.Right);
            a.Tick(FigureClip.Walk, 0f, 0f, 0f, Tick);
            float cells = Stride(FigureClip.Walk) * 0.25f;
            a.Tick(FigureClip.Walk, 0f, cells, 0f, Tick);

            Assert.AreEqual(0.25f, a.Phase, Eps);
        }

        [Test]
        public void Phase_WrapsAndStartsFromZeroOutOfANonGait()
        {
            var a = new FigureAnimator(Config, false);
            a.Reset(Facing4.Right);
            a.Tick(FigureClip.Idle, 0f, 0f, 0f, Tick);
            a.Tick(FigureClip.Walk, 0f, Stride(FigureClip.Walk) * 1.3f, 0f, Tick);
            Assert.AreEqual(0.3f, a.Phase, Eps);

            a.Tick(FigureClip.Idle, 0f, 0f, 0f, Tick);
            a.Tick(FigureClip.Walk, 0f, 0f, 0f, Tick);
            Assert.AreEqual(0f, a.Phase, Eps, "a gait that begins from a stand starts at the first key");
        }

        [Test]
        public void Phase_IsKeptFromGaitToGait()
        {
            var a = new FigureAnimator(Config, false);
            a.Reset(Facing4.Right);
            a.Tick(FigureClip.Walk, 0f, Stride(FigureClip.Walk) * 0.4f, 0f, Tick);
            a.Tick(FigureClip.Run, 0f, 0f, 0f, Tick);

            Assert.AreEqual(0.4f, a.Phase, Eps);
        }

        [Test]
        public void Phase_AdvancesInStartle_OnTheRunStride()
        {
            var a = new FigureAnimator(Config, true);
            a.Reset(Facing4.Right);
            a.Tick(FigureClip.Startle, 0f, 0f, 0f, Tick);
            a.Tick(FigureClip.Startle, 0f, Stride(FigureClip.Run) * 0.3f, 0f, Tick);

            Assert.AreEqual(0.3f, a.Phase, Eps);
        }

        [Test]
        public void Phase_TurnAdvancesByTheAngleTurned()
        {
            var a = new FigureAnimator(Config, false);
            a.Reset(Facing4.Right);
            a.Tick(FigureClip.Turn, 0f, 0f, 0f, Tick);
            a.Tick(FigureClip.Turn, 0f, 0f, -Config.turnDegreesPerCycle * 0.5f, Tick);

            Assert.AreEqual(0.5f, a.Phase, Eps);
        }

        [Test]
        public void TorchArm_FollowsTheSimFacing()
        {
            Assert.AreEqual(Config.torchArmDegrees + Config.torchFollow * 20f, Settled(FigureClip.Idle, true, 20f).Pose.NearArm, Eps);
            Assert.AreEqual(Config.torchArmDegrees + Config.torchFollow * 20f, Settled(FigureClip.Idle, true, 160f).Pose.NearArm, Eps);
            Assert.AreEqual(Config.torchArmDegrees - Config.torchFollow * 20f, Settled(FigureClip.Walk, true, -20f).Pose.NearArm, Eps);
            Assert.AreEqual(Config.torchArmDegrees, Settled(FigureClip.Look, true, 90f).Pose.NearArm, Eps);
            Assert.AreEqual(3f, Settled(FigureClip.Idle, false, 20f).Pose.NearArm, Eps, "no torch, no raised arm");
            Assert.AreEqual(85f, Settled(FigureClip.Catch, true, 20f).Pose.NearArm, Eps, "a grab lets go of the torch");
        }

        [TestCase(20f, 20f)]
        [TestCase(160f, 20f)]
        [TestCase(-20f, -20f)]
        [TestCase(90f, 0f)]
        public void GunArm_PointsAlongTheExactFacing(float facing, float raise)
        {
            Assert.AreEqual(90f + raise, Settled(FigureClip.Aim, true, facing).Pose.FarArm, Eps);
        }

        [Test]
        public void Torch_NeverLooksAwayFromTheCone()
        {
            var a = new FigureAnimator(Config, true);
            a.Reset(Facing4.Right);
            for (int i = 0; i < 60 * 12; i++)
            {
                a.Tick(FigureClip.Idle, 0f, 0f, 0f, Tick);
                Assert.AreEqual(0, a.Pose.HeadTurn);
            }
        }

        [Test]
        public void Facing_DoesNotFlipOnJitter()
        {
            var a = new FigureAnimator(Config, false);
            a.Reset(Facing4.Right);
            for (int i = 0; i < 100; i++)
            {
                a.Tick(FigureClip.Idle, 45f + (i % 2 == 0 ? 4f : -4f), 0f, 0f, Tick);
                Assert.AreEqual(Facing4.Right, a.Facing);
            }
            a.Tick(FigureClip.Idle, 80f, 0f, 0f, Tick);
            Assert.AreEqual(Facing4.Back, a.Facing);
        }

        [Test]
        public void HideAmount_FadesInAndOutOverTheFadeTime()
        {
            var a = new FigureAnimator(Config, false);
            a.Reset(Facing4.Front);
            a.Tick(FigureClip.Hide, -90f, 0f, 0f, Config.hideFadeSeconds * 0.5f);
            Assert.AreEqual(0.5f, a.HideAmount, Eps);
            a.Tick(FigureClip.Hide, -90f, 0f, 0f, Config.hideFadeSeconds);
            Assert.AreEqual(1f, a.HideAmount, Eps);
            a.Tick(FigureClip.Idle, -90f, 0f, 0f, Config.hideFadeSeconds * 0.25f);
            Assert.AreEqual(0.75f, a.HideAmount, Eps);
        }

        [Test]
        public void Tick_AllocatesNothing()
        {
            var a = new FigureAnimator(Config, true);
            a.Reset(Facing4.Right);
            FigureClip[] clips = { FigureClip.Walk, FigureClip.Run, FigureClip.Hide, FigureClip.Startle, FigureClip.Idle, FigureClip.Turn };
            for (int i = 0; i < 100; i++) a.Tick(clips[i % clips.Length], i * 7f, 0.01f, 1f, Tick);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 2000; i++) a.Tick(clips[(i / 30) % clips.Length], i * 3f, 0.01f, 1f, Tick);
            });

            Assert.AreEqual(0L, bytes);
        }

        [Test]
        public void Settle_StartsInsideTheClip()
        {
            var a = new FigureAnimator(Config, true);
            a.Settle(FigureClip.Down, 180f, Config.downSeconds);
            Assert.AreEqual(Facing4.Left, a.Facing);
            Assert.AreEqual(90f, a.Pose.Lean, Eps, "he lies before the first tick");
            a.Tick(FigureClip.Down, 180f, 0f, 0f, Tick);
            Assert.AreEqual(90f, a.Pose.Lean, Eps, "and does not fall again");
        }

        [TestCase(0f, 1f)]
        [TestCase(180f, -1f)]
        [TestCase(90f, 1f)]
        [TestCase(-90f, 1f)]
        [TestCase(-170f, -1f)]
        public void AFallenGuard_LiesFacingTheViewer_TippedToTheSideHeFaced(float facing, float side)
        {
            var a = new FigureAnimator(Config, true);
            a.Settle(FigureClip.Fallen, facing, Config.downSeconds);
            Assert.AreEqual(Facing4.Front, a.Facing, "front on, whichever way he looked");
            Assert.AreEqual(side * Config.fallenRollDegrees, a.Pose.Roll, Eps);
            Assert.AreEqual(Config.fallenArmSpread, a.Pose.ArmSpread, Eps, "arms out away from the body");
            Assert.AreEqual(0f, a.Pose.Lean, Eps, "not squashed");
            Assert.AreEqual(a.Pose.NearLeg, a.Pose.FarLeg, Eps, "legs together");
            a.Tick(FigureClip.Fallen, facing, 0f, 0f, Tick);
            Assert.AreEqual(Facing4.Front, a.Facing);
            Assert.AreEqual(side * Config.fallenRollDegrees, a.Pose.Roll, Eps, "and does not fall again");
        }

        [Test]
        public void AFallingGuard_MovesEveryPartSmoothly_FromTheFirstFrame()
        {
            FigureAnimator a = Settled(FigureClip.Idle, true, -90f);
            var before = new PartPlacement[FigureRig.PartCount];
            var after = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(a.Pose, a.Facing, Config, before);
            float worst = 0f;
            for (int i = 0; i < 40; i++)
            {
                a.Tick(FigureClip.Fallen, 0f, 0f, 0f, Tick);
                FigureRig.Solve(a.Pose, a.Facing, Config, after);
                for (int p = 0; p < FigureRig.PartCount; p++)
                    worst = Math.Max(worst, Math.Max(Math.Abs(after[p].Y - before[p].Y), Math.Abs(after[p].X - before[p].X)));
                (before, after) = (after, before);
            }
            Assert.Less(worst, MaxUnitsPerFrame, "no part jumps; a fall of this size needs about " + MaxUnitsPerFrame + " at most");
        }

        [Test]
        public void AFallingGuard_StartsWhereHeStood()
        {
            FigureAnimator a = Settled(FigureClip.Idle, true, -90f);
            var standing = new PartPlacement[FigureRig.PartCount];
            var first = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(a.Pose, a.Facing, Config, standing);
            a.Tick(FigureClip.Fallen, 0f, 0f, 0f, Tick);
            FigureRig.Solve(a.Pose, a.Facing, Config, first);
            Assert.AreEqual(standing[(int)FigurePart.Head].Y, first[(int)FigurePart.Head].Y, MaxUnitsPerFrame, "the head has not dropped yet");
        }

        [Test]
        public void AFallingGuard_TipsOverFromUpright()
        {
            Assert.AreEqual(0f, ClipLibrary.Evaluate(FigureClip.Fallen, 0f, 0f, false, Config).Roll, Eps);
            float half = ClipLibrary.Evaluate(FigureClip.Fallen, 0f, Config.downSeconds / 2f, false, Config).Roll;
            Assert.Greater(half, 0f);
            Assert.Less(half, Config.fallenRollDegrees);
        }

        [Test]
        public void ThePrisonersDown_StaysInSideProfile()
        {
            var a = new FigureAnimator(Config, false);
            a.Settle(FigureClip.Down, 180f, Config.downSeconds);
            Assert.AreEqual(Facing4.Left, a.Facing);
            Assert.AreEqual(0f, a.Pose.Roll, Eps);
            Assert.AreEqual(90f, a.Pose.Lean, Eps);
            Assert.AreEqual(FigurePose.DefaultArmSpread, a.Pose.ArmSpread, Eps);
        }

        [Test]
        public void TheItemArm_MovesOnlyTheNearArm_AndGivesItBack()
        {
            FigureAnimator plain = Settled(FigureClip.Walk);
            FigureAnimator armed = Settled(FigureClip.Walk);
            armed.Arm.Start(ItemGesture.Point);
            for (int i = 0; i < 60; i++)
            {
                plain.Tick(FigureClip.Walk, 0f, 0.03f, 0f, Tick);
                armed.Tick(FigureClip.Walk, 0f, 0.03f, 0f, Tick);
                if (i == 0) Assert.AreEqual(90f, armed.Pose.NearArm, Eps, "level at once");
                Assert.AreEqual(plain.Pose.NearLeg, armed.Pose.NearLeg);
                Assert.AreEqual(plain.Pose.FarArm, armed.Pose.FarArm);
                Assert.AreEqual(plain.Pose.UpperLift, armed.Pose.UpperLift);
            }
            Assert.AreEqual(ItemGesture.None, armed.Arm.Gesture);
            Assert.AreEqual(plain.Pose.NearArm, armed.Pose.NearArm);
        }
    }
}
