using System;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class ClipTests
    {
        const float Eps = 1e-3f;
        static readonly AnimConfig Config = new AnimConfig();

        // nearLeg, farLeg, nearArm, farArm, lean, lift for each of the four keys, as drawn in the concept strip.
        static readonly float[][] Walk =
        {
            new float[] { 25, -25, -25, 25, 0, 0 }, new float[] { 5, -5, -5, 5, 0, 2 },
            new float[] { -25, 25, 25, -25, 0, 0 }, new float[] { -5, 5, 5, -5, 0, 2 },
        };

        static readonly float[][] Run =
        {
            new float[] { 45, -45, -60, 60, 14, 0 }, new float[] { 18, -22, -25, 25, 14, 6 },
            new float[] { -45, 45, 60, -60, 14, 0 }, new float[] { -22, 18, 25, -25, 14, 6 },
        };

        static readonly float[][] Sneak =
        {
            new float[] { 40, -32, -20, 10, 30, -2 }, new float[] { 16, -12, -10, 5, 30, -1 },
            new float[] { -32, 40, 10, -20, 30, -2 }, new float[] { -12, 16, 5, -10, 30, -1 },
        };

        static readonly float[][] Turn =
        {
            new float[] { 12, -12, -5, 5, 0, 0 }, new float[] { 2, -2, -1, 1, 0, 1 },
            new float[] { -12, 12, 5, -5, 0, 0 }, new float[] { -2, 2, 1, -1, 0, 1 },
        };

        static float[][] Keys(FigureClip clip)
        {
            switch (clip)
            {
                case FigureClip.Walk: return Walk;
                case FigureClip.Run: return Run;
                case FigureClip.Sneak: return Sneak;
                default: return Turn;
            }
        }

        static float Hip(FigurePose p) =>
            1f + 30f * p.LegScale * Math.Max((float)Math.Cos(p.NearLeg * Math.PI / 180), (float)Math.Cos(p.FarLeg * Math.PI / 180)) + p.Lift;

        [TestCase(FigureClip.Walk)]
        [TestCase(FigureClip.Run)]
        [TestCase(FigureClip.Sneak)]
        [TestCase(FigureClip.Turn)]
        public void Gait_AtItsKeyTimes_EqualsTheConceptAngles(FigureClip clip)
        {
            GaitClip gait = ClipLibrary.Gait(clip);
            float[][] keys = Keys(clip);
            float[] at = { 0f, gait.PassAt, 0.5f, 0.5f + gait.PassAt };
            for (int k = 0; k < 4; k++)
            {
                FigurePose p = ClipLibrary.Evaluate(clip, at[k], 0f, false, Config);
                float[] want = keys[k];
                string where = clip + " key " + k;
                Assert.AreEqual(want[0], p.NearLeg, Eps, where + " nearLeg");
                Assert.AreEqual(want[1], p.FarLeg, Eps, where + " farLeg");
                Assert.AreEqual(want[2], p.NearArm, Eps, where + " nearArm");
                Assert.AreEqual(want[3], p.FarArm, Eps, where + " farArm");
                Assert.AreEqual(want[4], p.Lean, Eps, where + " lean");
                Assert.AreEqual(want[5], p.Lift, Eps, where + " lift");
            }
        }

        [TestCase(FigureClip.Walk)]
        [TestCase(FigureClip.Run)]
        [TestCase(FigureClip.Sneak)]
        [TestCase(FigureClip.Turn)]
        public void Gait_WrapsWithoutAJump(FigureClip clip)
        {
            FigurePose end = ClipLibrary.Evaluate(clip, 0.9999f, 0f, false, Config);
            FigurePose start = ClipLibrary.Evaluate(clip, 0f, 0f, false, Config);
            FigurePose over = ClipLibrary.Evaluate(clip, 1f, 0f, false, Config);
            Assert.AreEqual(start.NearLeg, end.NearLeg, 0.2f);
            Assert.AreEqual(start.NearArm, end.NearArm, 0.2f);
            Assert.AreEqual(start.NearLeg, over.NearLeg, Eps);

            FigurePose before = start;
            for (int i = 1; i <= 200; i++)
            {
                FigurePose p = ClipLibrary.Evaluate(clip, i / 200f, 0f, false, Config);
                Assert.Less(Math.Abs(p.NearLeg - before.NearLeg), 8f, clip + " jumps at " + i);
                before = p;
            }
        }

        [Test]
        public void Gait_Stride_IsTheFootSpanOfTheLegSwing()
        {
            float walk = (float)(2 * FigureRig.FootLength * (Math.Sin(25 * Math.PI / 180) - Math.Sin(-25 * Math.PI / 180)));
            Assert.AreEqual(walk, ClipLibrary.Gait(FigureClip.Walk).StrideUnits, Eps);
            Assert.Greater(ClipLibrary.Gait(FigureClip.Run).StrideUnits, ClipLibrary.Gait(FigureClip.Walk).StrideUnits);
        }

        [Test]
        public void Idle_OnlyLooksAroundWhenAllowed()
        {
            float inWindow = Config.lookSeconds * 0.5f + 0.1f;
            float inSecondWindow = Config.lookSeconds * 0.5f + Config.lookHoldSeconds + 0.1f;

            Assert.AreEqual(-1, ClipLibrary.Evaluate(FigureClip.Idle, 0f, inWindow, true, Config).HeadTurn);
            Assert.AreEqual(1, ClipLibrary.Evaluate(FigureClip.Idle, 0f, inSecondWindow, true, Config).HeadTurn);
            Assert.AreEqual(0, ClipLibrary.Evaluate(FigureClip.Idle, 0f, 0.1f, true, Config).HeadTurn);
            Assert.AreEqual(-1, ClipLibrary.Evaluate(FigureClip.Idle, 0f, inWindow + Config.lookSeconds, true, Config).HeadTurn);
            Assert.AreEqual(0, ClipLibrary.Evaluate(FigureClip.Idle, 0f, inWindow, false, Config).HeadTurn);
            Assert.AreEqual(0, ClipLibrary.Evaluate(FigureClip.Idle, 0f, inSecondWindow, false, Config).HeadTurn);
        }

        [Test]
        public void Idle_Breathes()
        {
            float up = Config.breathSeconds * 0.25f;
            Assert.AreEqual(Config.breathUnits, ClipLibrary.Evaluate(FigureClip.Idle, 0f, up, false, Config).UpperLift, Eps);
            Assert.AreEqual(0f, ClipLibrary.Evaluate(FigureClip.Idle, 0f, 0f, false, Config).UpperLift, Eps);
        }

        [Test]
        public void Hide_IsLowerThanSneak()
        {
            float lowestSneak = float.MaxValue;
            for (int i = 0; i < 100; i++)
                lowestSneak = Math.Min(lowestSneak, Hip(ClipLibrary.Evaluate(FigureClip.Sneak, i / 100f, 0f, false, Config)));
            FigurePose hide = ClipLibrary.Evaluate(FigureClip.Hide, 0f, 0f, false, Config);

            Assert.Less(Hip(hide), lowestSneak);
            Assert.Greater(hide.Lean, Sneak[0][4]);
        }

        [Test]
        public void Escaped_Hops()
        {
            FigurePose ground = ClipLibrary.Evaluate(FigureClip.Escaped, 0f, 0f, false, Config);
            FigurePose top = ClipLibrary.Evaluate(FigureClip.Escaped, 0f, Config.cheerSeconds * 0.5f, false, Config);
            FigurePose next = ClipLibrary.Evaluate(FigureClip.Escaped, 0f, Config.cheerSeconds, false, Config);

            Assert.AreEqual(0f, ground.Lift, Eps);
            Assert.AreEqual(Config.cheerHopUnits, top.Lift, Eps);
            Assert.AreEqual(0f, next.Lift, Eps);
            Assert.AreEqual(160f, top.NearArm, Eps);
            Assert.AreEqual(20f + Config.cheerArmDegrees, top.ArmSpread, Eps);
        }

        [Test]
        public void Catch_Breathes()
        {
            float up = Config.breathSeconds * 0.25f;
            Assert.AreEqual(Config.breathUnits, ClipLibrary.Evaluate(FigureClip.Catch, 0f, up, false, Config).UpperLift, Eps);
            Assert.AreNotEqual(ClipLibrary.Evaluate(FigureClip.Catch, 0f, 0f, false, Config).UpperLift,
                ClipLibrary.Evaluate(FigureClip.Catch, 0f, up, false, Config).UpperLift);
        }

        [Test]
        public void Aim_HoldsTheGunArmLevelAndStill()
        {
            for (float t = 0f; t < Config.breathSeconds; t += 0.1f)
            {
                FigurePose p = ClipLibrary.Evaluate(FigureClip.Aim, 0f, t, false, Config);
                Assert.AreEqual(90f, p.FarArm, Eps);
                Assert.AreEqual(0f, p.UpperLift, Eps);
            }
        }

        [Test]
        public void Down_EndsFlatOnTheGround_AndStaysThere()
        {
            FigurePose half = ClipLibrary.Evaluate(FigureClip.Down, 0f, Config.downSeconds * 0.5f, false, Config);
            FigurePose lying = ClipLibrary.Evaluate(FigureClip.Down, 0f, Config.downSeconds, false, Config);
            FigurePose later = ClipLibrary.Evaluate(FigureClip.Down, 0f, Config.downSeconds + 5f, false, Config);

            Assert.Less(half.Lean, 45f, "a fall starts slowly");
            Assert.AreEqual(90f, lying.Lean, Eps);
            Assert.AreEqual(lying.Lean, later.Lean, Eps);
            var parts = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(lying, Facing4.Left, Config, parts);
            foreach (PartPlacement part in parts) Assert.Less(part.Y, FigureRig.StandingHeight * 0.15f);
        }

        [Test]
        public void Shocked_ShakesStiffArms_AndStaysOnItsFeet()
        {
            float quarter = 1f / (4f * Config.shakeHertz);
            FigurePose a = ClipLibrary.Evaluate(FigureClip.Shocked, 0f, quarter, false, Config);
            FigurePose b = ClipLibrary.Evaluate(FigureClip.Shocked, 0f, 3f * quarter, false, Config);
            Assert.AreEqual(35f + Config.shakeDegrees, a.NearArm, Eps);
            Assert.AreEqual(35f - Config.shakeDegrees, a.FarArm, Eps);
            Assert.AreEqual(b.FarArm, a.NearArm, Eps);
            Assert.AreEqual(b.NearArm, a.FarArm, Eps);
            for (int i = 0; i < 20; i++)
            {
                FigurePose p = ClipLibrary.Evaluate(FigureClip.Shocked, 0f, i * 0.013f, false, Config);
                Assert.AreEqual(0f, p.Lean, Eps);
                Assert.GreaterOrEqual(p.Lift, 0f);
                Assert.LessOrEqual(p.Lift, Config.shakeUnits + Eps);
            }
        }

        [Test]
        public void Startle_HopsOverRunningLegs()
        {
            FigurePose runLegs = ClipLibrary.Evaluate(FigureClip.Run, 0.3f, 0f, false, Config);
            FigurePose start = ClipLibrary.Evaluate(FigureClip.Startle, 0.3f, 0f, false, Config);
            FigurePose mid = ClipLibrary.Evaluate(FigureClip.Startle, 0.3f, Config.startleSeconds * 0.5f, false, Config);

            Assert.AreEqual(runLegs.NearLeg, mid.NearLeg, Eps);
            Assert.AreEqual(60f, mid.NearArm, Eps);
            Assert.AreEqual(-Config.startleLeanDegrees, mid.Lean, Eps);
            Assert.AreEqual(runLegs.Lift, start.Lift, Eps);
            Assert.AreEqual(runLegs.Lift + Config.startleHopUnits, mid.Lift, Eps);
        }
    }
}
