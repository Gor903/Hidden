using System;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class FigureRigTests
    {
        const float Eps = 1e-3f;
        const float DriftCells = 0.03f;
        const float HeadTopAbovePivot = 19f;
        const float MaxSink = 2.5f;
        const float MinVisibleDrop = 8f;
        const float FloatAllowance = 1f;
        static readonly AnimConfig Config = new AnimConfig();

        static PartPlacement[] Solve(FigurePose pose, Facing4 facing)
        {
            var into = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(pose, facing, Config, into);
            return into;
        }

        static PartPlacement At(PartPlacement[] parts, FigurePart part) => parts[(int)part];

        [Test]
        public void ATinyRoll_IsAlmostNoRoll()
        {
            var pose = new FigurePose(armSpread: 35f);
            PartPlacement[] flat = Solve(pose, Facing4.Front);
            PartPlacement[] nudged = Solve(pose.WithRoll(0.5f), Facing4.Front);
            for (int i = 0; i < FigureRig.PartCount; i++)
            {
                Assert.AreEqual(flat[i].X, nudged[i].X, 1f, "part " + i);
                Assert.AreEqual(flat[i].Y, nudged[i].Y, 1f, "part " + i);
            }
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ARolledFigure_TurnsAsOnePiece_AndKeepsItsSize(float side)
        {
            float roll = side * 82f;
            PartPlacement[] flat = Solve(new FigurePose(armSpread: 35f), Facing4.Front);
            PartPlacement[] lying = Solve(new FigurePose(armSpread: 35f, roll: roll), Facing4.Front);
            foreach (FigurePart part in new[] { FigurePart.Torso, FigurePart.Head, FigurePart.NearLeg, FigurePart.NearArm })
            {
                Assert.AreEqual(flat[(int)part].ScaleX, lying[(int)part].ScaleX, Eps, part.ToString());
                Assert.AreEqual(flat[(int)part].ScaleY, lying[(int)part].ScaleY, Eps, part.ToString());
                Assert.AreEqual(flat[(int)part].Rotation - roll, lying[(int)part].Rotation, Eps, part.ToString());
            }
            PartPlacement head = At(lying, FigurePart.Head);
            PartPlacement feet = At(lying, FigurePart.NearShoe);
            Assert.AreEqual(side, Math.Sign(head.X), "a positive roll tips him to the right, head first");
            Assert.AreEqual(-side, Math.Sign(feet.X), "and the feet go the other way");
            Assert.Less(Math.Abs(At(lying, FigurePart.Torso).Y - At(lying, FigurePart.Head).Y), FigureRig.StandingHeight / 4f, "head and torso at the same height");
        }

        [Test]
        public void Right_IsTheMirrorOfLeft()
        {
            var pose = new FigurePose(25, -20, -30, 40, lean: 14, lift: 3, upperLift: 0.5f);
            PartPlacement[] left = Solve(pose, Facing4.Left);
            PartPlacement[] right = Solve(pose, Facing4.Right);

            for (int i = 0; i < FigureRig.PartCount; i++)
            {
                string part = ((FigurePart)i).ToString();
                Assert.AreEqual(-left[i].X, right[i].X, Eps, part + " x");
                Assert.AreEqual(left[i].Y, right[i].Y, Eps, part + " y");
                Assert.AreEqual(-left[i].Rotation, right[i].Rotation, Eps, part + " rotation");
                Assert.AreEqual(-left[i].ScaleX, right[i].ScaleX, Eps, part + " scale x");
                Assert.AreEqual(left[i].ScaleY, right[i].ScaleY, Eps, part + " scale y");
            }
            Assert.AreEqual(1f, left[(int)FigurePart.Torso].ScaleX, Eps, "the art faces left");
        }

        [Test]
        public void ForwardLeg_PointsWhereTheFigureFaces()
        {
            var pose = new FigurePose(30, -30);
            PartPlacement[] left = Solve(pose, Facing4.Left);
            PartPlacement[] right = Solve(pose, Facing4.Right);

            Assert.Less(At(left, FigurePart.NearShoe).X, At(left, FigurePart.NearLeg).X, "left-facing forward foot is on the left");
            Assert.Greater(At(left, FigurePart.FarShoe).X, At(left, FigurePart.FarLeg).X, "the far foot trails");
            Assert.Greater(At(right, FigurePart.NearShoe).X, At(right, FigurePart.NearLeg).X, "right-facing forward foot is on the right");
        }

        [Test]
        public void Lean_TipsTheHeadForward()
        {
            var pose = new FigurePose(lean: 30);
            Assert.Less(At(Solve(pose, Facing4.Left), FigurePart.Head).X, -2f);
            Assert.Greater(At(Solve(pose, Facing4.Right), FigurePart.Head).X, 2f);
        }

        [Test]
        public void Standing_HeadIsAtTheStandingHeight()
        {
            PartPlacement[] parts = Solve(FigurePose.Neutral, Facing4.Front);
            float top = At(parts, FigurePart.Head).Y + HeadTopAbovePivot;
            Assert.AreEqual(FigureRig.StandingHeight, top, 2f);
        }

        [Test]
        public void HandsUp_PutsHandsAboveTheShoulders()
        {
            PartPlacement[] up = Solve(new FigurePose(nearArm: 165, farArm: 150, armSpread: 20), Facing4.Front);
            PartPlacement[] down = Solve(new FigurePose(nearArm: 0, farArm: 0), Facing4.Front);

            foreach (FigurePart arm in new[] { FigurePart.NearArm, FigurePart.FarArm })
            {
                PartPlacement a = At(up, arm);
                Assert.Greater(a.Y - 22f * a.ScaleY, a.Y, arm + " hand should be above its shoulder");
                PartPlacement d = At(down, arm);
                Assert.Less(d.Y - 22f * d.ScaleY, d.Y, arm + " hand should hang below its shoulder");
            }
        }

        [Test]
        public void Cheering_PutsBothArmsUpAndOut()
        {
            PartPlacement[] parts = Solve(ClipLibrary.Cheer, Facing4.Front);
            PartPlacement near = At(parts, FigurePart.NearArm);
            PartPlacement far = At(parts, FigurePart.FarArm);
            Assert.AreEqual(-1f, near.ScaleY, Eps);
            Assert.AreEqual(-1f, far.ScaleY, Eps);
            Assert.AreEqual(30f, near.Rotation, Eps);
            Assert.AreEqual(-30f, far.Rotation, Eps);
            Assert.Greater(near.Y - 22f * near.ScaleY, near.Y, "the hand is above the shoulder");
        }

        [Test]
        public void HandsUp_ThroughTheBack_AlsoRaiseTheHands()
        {
            PartPlacement a = At(Solve(new FigurePose(nearArm: 165, farArm: 150, armSpread: 20), Facing4.Back), FigurePart.NearArm);
            Assert.Greater(a.Y - 22f * a.ScaleY, a.Y);
        }

        [Test]
        public void Sneak_FromBehind_IsClearlyLowerThanWalk()
        {
            float walk = At(Solve(ClipLibrary.Evaluate(FigureClip.Walk, 0f, 0f, false, Config), Facing4.Back), FigurePart.Head).Y;
            float sneak = At(Solve(ClipLibrary.Evaluate(FigureClip.Sneak, 0f, 0f, false, Config), Facing4.Back), FigurePart.Head).Y;

            Assert.Greater(walk - sneak, MinVisibleDrop, "a figure creeping up the map must read as crouched, not walking");
        }

        [Test]
        public void Lean_FromTheFront_IsUnchanged()
        {
            FigurePose sneak = ClipLibrary.Evaluate(FigureClip.Sneak, 0f, 0f, false, Config);
            PartPlacement[] parts = Solve(sneak, Facing4.Front);
            float ts = Math.Max(Config.minLimbScale, (float)(Math.Cos(30 * Math.PI / 180) - Config.depthSwing * Math.Sin(30 * Math.PI / 180)));

            Assert.AreEqual(ts, At(parts, FigurePart.Torso).ScaleY, Eps);
        }

        [Test]
        public void Lean_BackwardFromBehind_AlsoShortens()
        {
            PartPlacement[] parts = Solve(new FigurePose(lean: -30), Facing4.Back);
            Assert.Less(At(parts, FigurePart.Torso).ScaleY, 0.8f);
        }

        [Test]
        public void BackwardSwungArm_ShortensWithoutFlipping()
        {
            foreach (Facing4 view in new[] { Facing4.Front, Facing4.Back })
            {
                PartPlacement[] parts = Solve(new FigurePose(nearArm: -60, farArm: 60, lean: 14), view);
                foreach (FigurePart arm in new[] { FigurePart.NearArm, FigurePart.FarArm })
                {
                    PartPlacement a = At(parts, arm);
                    Assert.Greater(a.ScaleY, 0f, view + " " + arm + " hangs below the shoulder, so it must not flip");
                }
                Assert.Less(At(parts, FigurePart.NearArm).ScaleY, 1f, view + " the backward arm is foreshortened");
            }
        }

        [TestCase(FigureClip.Walk)]
        [TestCase(FigureClip.Run)]
        [TestCase(FigureClip.Sneak)]
        public void PlantedFoot_StaysPut_WhenWalkingSideways(FigureClip clip)
        {
            GaitClip gait = ClipLibrary.Gait(clip);
            float limit = DriftCells * FigureRig.StandingHeight / Config.figureHeight;

            foreach (Facing4 side in new[] { Facing4.Left, Facing4.Right })
            {
                float heading = side == Facing4.Left ? -1f : 1f;
                AssertPlanted(clip, gait, side, heading, FigurePart.NearShoe, 0f, limit);
                AssertPlanted(clip, gait, side, heading, FigurePart.FarShoe, 0.5f, limit);
            }
        }

        static void AssertPlanted(FigureClip clip, GaitClip gait, Facing4 side, float heading, FigurePart foot, float from, float limit)
        {
            float first = float.NaN;
            for (int i = 0; i <= 50; i++)
            {
                float phase = from + 0.5f * i / 50f;
                PartPlacement shoe = At(Solve(ClipLibrary.Evaluate(clip, phase, 0f, false, Config), side), foot);
                float world = heading * gait.StrideUnits * (phase - from) + shoe.X;
                if (i == 0) first = world;
                Assert.AreEqual(first, world, limit, clip + " " + side + " " + foot + " slid at phase " + phase);
            }
        }

        [Test]
        public void Lens_SitsAtTheEndOfTheTorch()
        {
            var pose = new FigurePose(nearArm: 62);
            PartPlacement[] parts = Solve(pose, Facing4.Left);
            PartPlacement arm = At(parts, FigurePart.NearArm);
            PartPlacement lens = At(parts, FigurePart.Lens);

            float dx = lens.X - arm.X;
            float dy = lens.Y - arm.Y;
            Assert.AreEqual(FigureRig.TorchLength, (float)Math.Sqrt(dx * dx + dy * dy), 0.01f);
            Assert.AreEqual(arm.Rotation, lens.Rotation, Eps);
            Assert.Less(dx, 0f, "a left-facing figure holds the torch ahead, to the left");
        }

        [Test]
        public void SideShoes_NeverSinkBelowTheGround()
        {
            foreach (FigureClip clip in new[] { FigureClip.Walk, FigureClip.Run, FigureClip.Sneak })
                for (int i = 0; i < 40; i++)
                    foreach (Facing4 f in new[] { Facing4.Left, Facing4.Right })
                    {
                        PartPlacement[] parts = Solve(ClipLibrary.Evaluate(clip, i / 40f, 0f, false, Config), f);
                        float low = Math.Min(At(parts, FigurePart.NearShoe).Y, At(parts, FigurePart.FarShoe).Y);
                        Assert.GreaterOrEqual(low - 3f, -MaxSink, clip + " " + f + " " + i);
                    }
        }

        [TestCase(FigureClip.Walk)]
        [TestCase(FigureClip.Run)]
        [TestCase(FigureClip.Sneak)]
        public void LowestShoe_StaysNearTheGround_ThroughTheGait(FigureClip clip)
        {
            for (int i = 0; i < 100; i++)
            {
                FigurePose pose = ClipLibrary.Evaluate(clip, i / 100f, 0f, false, Config);
                PartPlacement[] parts = Solve(pose, Facing4.Left);
                float sole = Math.Min(At(parts, FigurePart.NearShoe).Y, At(parts, FigurePart.FarShoe).Y) - 3f;

                Assert.LessOrEqual(sole, pose.Lift + FloatAllowance, clip + " floats at phase " + i / 100f + "; the hip must follow the leg angle");
                Assert.GreaterOrEqual(sole, -MaxSink, clip + " sinks at phase " + i / 100f);
            }
        }

        [Test]
        public void DrawOrder_HasEveryPartOnce_WithTheConceptsStacking()
        {
            foreach (Facing4 f in new[] { Facing4.Left, Facing4.Right, Facing4.Front, Facing4.Back })
            {
                FigurePart[] order = FigureRig.DrawOrder(f);
                Assert.AreEqual(FigureRig.PartCount, order.Length);
                for (int i = 0; i < FigureRig.PartCount; i++) CollectionAssert.Contains(order, (FigurePart)i);
            }

            FigurePart[] side = FigureRig.DrawOrder(Facing4.Left);
            Assert.Less(Array.IndexOf(side, FigurePart.Head), Array.IndexOf(side, FigurePart.NearArm), "near arm over the head");
            Assert.Less(Array.IndexOf(side, FigurePart.NearArm), Array.IndexOf(side, FigurePart.NearLeg));
            Assert.AreEqual(FigurePart.Head, FigureRig.DrawOrder(Facing4.Front)[FigureRig.PartCount - 1]);
            FigurePart[] back = FigureRig.DrawOrder(Facing4.Back);
            Assert.Less(Array.IndexOf(back, FigurePart.NearArm), Array.IndexOf(back, FigurePart.Torso), "arms behind the torso seen from behind");
        }

        [Test]
        public void HeadSprite_TurnsToTheOtherView()
        {
            Assert.AreEqual(HeadKind.Side, FigureRig.HeadSprite(Facing4.Left, 0, out bool m0));
            Assert.IsFalse(m0);
            Assert.AreEqual(HeadKind.Front, FigureRig.HeadSprite(Facing4.Right, -1, out bool m1));
            Assert.IsFalse(m1);
            Assert.AreEqual(HeadKind.Side, FigureRig.HeadSprite(Facing4.Front, -1, out bool m2));
            Assert.IsFalse(m2);
            Assert.AreEqual(HeadKind.Side, FigureRig.HeadSprite(Facing4.Front, 1, out bool m3));
            Assert.IsTrue(m3);
            Assert.AreEqual(HeadKind.Side, FigureRig.HeadSprite(Facing4.Back, 1, out bool m4));
            Assert.IsTrue(m4);
            Assert.AreEqual(HeadKind.Back, FigureRig.HeadSprite(Facing4.Back, 0, out _));
        }

        [Test]
        public void FrontFacingHead_ShowsSideHeadMirroredOnlyForAPositiveTurn()
        {
            PartPlacement[] plus = Solve(new FigurePose(headTurn: 1), Facing4.Front);
            PartPlacement[] minus = Solve(new FigurePose(headTurn: -1), Facing4.Front);
            Assert.AreEqual(-1f, At(plus, FigurePart.Head).ScaleX, Eps);
            Assert.AreEqual(1f, At(minus, FigurePart.Head).ScaleX, Eps);
        }

        [Test]
        public void Solve_AllocatesNothing()
        {
            var into = new PartPlacement[FigureRig.PartCount];
            var pose = new FigurePose(25, -25, -25, 25, lean: 10);
            Facing4[] views = { Facing4.Left, Facing4.Right, Facing4.Front, Facing4.Back };
            for (int i = 0; i < 20; i++) FigureRig.Solve(pose, views[i % 4], Config, into);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 2000; i++)
                {
                    FigureRig.Solve(pose, views[i % 4], Config, into);
                    FigureRig.DrawOrder(views[i % 4]);
                    FigureRig.HeadSprite(views[i % 4], i % 3 - 1, out _);
                }
            });

            Assert.AreEqual(0L, bytes);
        }
    }
}
