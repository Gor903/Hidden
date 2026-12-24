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
    }
}
