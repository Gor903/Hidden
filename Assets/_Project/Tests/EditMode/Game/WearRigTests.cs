using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class WearRigTests
    {
        const float Eps = 1e-3f;
        const float HandUnits = 22f;
        const float Lying = 90f;
        static readonly AnimConfig Config = new AnimConfig();
        static readonly Facing4[] Facings = { Facing4.Front, Facing4.Back, Facing4.Left, Facing4.Right };

        static PartPlacement[] Solve(FigurePose pose, Facing4 facing)
        {
            var into = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(pose, facing, Config, into);
            return into;
        }

        static bool Shows(WearLayer layer, Facing4 f, int turn) => WearRig.TryView(layer, f, turn, out _);

        [Test]
        public void Layers_AreNineAndTheEnumKnowsThem()
        {
            Assert.AreEqual(WearRig.LayerCount, Enum.GetValues(typeof(WearLayer)).Length);
        }

        [Test]
        public void BraceletAndBeads_SwapArms_InLeft()
        {
            foreach (Facing4 f in new[] { Facing4.Front, Facing4.Back, Facing4.Right })
            {
                Assert.AreEqual(FigurePart.NearArm, WearRig.PartOf(WearLayer.RightWrist, f), f.ToString());
                Assert.AreEqual(FigurePart.FarArm, WearRig.PartOf(WearLayer.LeftHand, f), f.ToString());
            }
            Assert.AreEqual(FigurePart.FarArm, WearRig.PartOf(WearLayer.RightWrist, Facing4.Left));
            Assert.AreEqual(FigurePart.NearArm, WearRig.PartOf(WearLayer.LeftHand, Facing4.Left));
        }

        [Test]
        public void TheBodyLayers_RideTheirParts_InEveryFacing()
        {
            foreach (Facing4 f in Facings)
            {
                Assert.AreEqual(FigurePart.Torso, WearRig.PartOf(WearLayer.Neck, f));
                Assert.AreEqual(FigurePart.Torso, WearRig.PartOf(WearLayer.Chest, f));
                Assert.AreEqual(FigurePart.NearArm, WearRig.PartOf(WearLayer.NearHand, f));
                Assert.AreEqual(FigurePart.FarArm, WearRig.PartOf(WearLayer.FarHand, f));
                foreach (WearLayer head in new[] { WearLayer.LeftEar, WearLayer.Face, WearLayer.Crown })
                    Assert.AreEqual(FigurePart.Head, WearRig.PartOf(head, f));
            }
        }

        [Test]
        public void Earring_IsHidden_WhenTheHeadLooksRight()
        {
            Assert.IsFalse(Shows(WearLayer.LeftEar, Facing4.Right, 0), "facing right");
            Assert.IsFalse(Shows(WearLayer.LeftEar, Facing4.Front, 1), "front, head turned right");
            Assert.IsFalse(Shows(WearLayer.LeftEar, Facing4.Back, 1), "back, head turned right");

            Assert.IsTrue(Shows(WearLayer.LeftEar, Facing4.Left, 0), "facing left");
            Assert.IsTrue(Shows(WearLayer.LeftEar, Facing4.Front, -1), "front, head turned left");
            Assert.IsTrue(Shows(WearLayer.LeftEar, Facing4.Back, -1), "back, head turned left");
            Assert.IsTrue(Shows(WearLayer.LeftEar, Facing4.Front, 0));
            Assert.IsTrue(Shows(WearLayer.LeftEar, Facing4.Back, 0));
        }

        [Test]
        public void Earring_ShowsOnAHeadTurnedToTheViewer_FromTheSide()
        {
            foreach (int turn in new[] { -1, 1 })
            {
                Assert.IsTrue(WearRig.TryView(WearLayer.LeftEar, Facing4.Left, turn, out HeadKind left));
                Assert.AreEqual(HeadKind.Front, left);
                Assert.IsTrue(WearRig.TryView(WearLayer.LeftEar, Facing4.Right, turn, out HeadKind right));
                Assert.AreEqual(HeadKind.Front, right);
            }
        }

        [Test]
        public void EveryOtherLayer_IsAlwaysInSight()
        {
            foreach (WearLayer layer in Enum.GetValues(typeof(WearLayer)).Cast<WearLayer>().Where(l => l != WearLayer.LeftEar))
                foreach (Facing4 f in Facings)
                    foreach (int turn in new[] { -1, 0, 1 })
                        Assert.IsTrue(Shows(layer, f, turn), layer + " " + f + " " + turn);
        }

        [Test]
        public void TheBodyLayers_UseTheViewOfTheFacing()
        {
            WearRig.TryView(WearLayer.Chest, Facing4.Front, 0, out HeadKind front);
            WearRig.TryView(WearLayer.Chest, Facing4.Back, 1, out HeadKind back);
            WearRig.TryView(WearLayer.Chest, Facing4.Left, 0, out HeadKind left);
            WearRig.TryView(WearLayer.Chest, Facing4.Right, -1, out HeadKind right);

            Assert.AreEqual(HeadKind.Front, front);
            Assert.AreEqual(HeadKind.Back, back, "a head turn does not turn the chest");
            Assert.AreEqual(HeadKind.Side, left);
            Assert.AreEqual(HeadKind.Side, right);
        }

        [Test]
        public void OrderOffsets_FollowThePlan_AndFitBetweenBodyParts()
        {
            var expected = new Dictionary<WearLayer, int>
            {
                [WearLayer.Neck] = -1, [WearLayer.NearHand] = 1, [WearLayer.FarHand] = 1, [WearLayer.Chest] = 1,
                [WearLayer.RightWrist] = 2, [WearLayer.LeftHand] = 2, [WearLayer.LeftEar] = 1, [WearLayer.Face] = 2, [WearLayer.Crown] = 3,
            };

            foreach (KeyValuePair<WearLayer, int> pair in expected)
            {
                Assert.AreEqual(pair.Value, WearRig.OrderOffset(pair.Key), pair.Key.ToString());
                Assert.That(pair.Value, Is.InRange(-1, WearRig.OrdersPerPart - 2), "between a part's own order and the next part's lowest layer");
            }
            Assert.AreEqual(6, WearRig.OrdersPerPart);
        }

        [Test]
        public void SunglassesBackView_IsTheOnlyMissingDrawing()
        {
            var drawn = new List<(WearLayer Layer, string Item)>
            {
                (WearLayer.Chest, "extra_gold_chain"), (WearLayer.RightWrist, "extra_gold_bracelet"), (WearLayer.LeftHand, "extra_prayer_beads"),
                (WearLayer.LeftEar, "extra_gold_earring"), (WearLayer.Face, "extra_sunglasses"),
            };
            drawn.AddRange(Catalogue.InSlot(ItemSlot.Cap).Where(c => !c.Free).Select(c => (WearLayer.Crown, c.Id)));
            var names = new HashSet<string>(PrisonerShapes.All().Select(p => p.Name));

            var missing = new List<string>();
            foreach ((WearLayer layer, string item) in drawn)
                foreach (Facing4 f in Facings)
                    foreach (int turn in new[] { -1, 0, 1 })
                    {
                        if (!WearRig.TryView(layer, f, turn, out HeadKind view)) continue;
                        if (!names.Contains(item + "_" + view.ToString().ToLowerInvariant()) && !names.Contains(item + "_any"))
                            missing.Add(item + " " + view);
                    }

            CollectionAssert.AreEquivalent(new[] { "extra_sunglasses Back" }, missing.Distinct());
        }

        [Test]
        public void Place_GivesTheBodyLayersTheirPartsPlacement()
        {
            PartPlacement[] body = Solve(FigurePose.Neutral.With(nearArm: 40), Facing4.Front);

            foreach (WearLayer layer in new[] { WearLayer.Neck, WearLayer.Chest, WearLayer.NearHand, WearLayer.FarHand, WearLayer.RightWrist, WearLayer.Crown })
            {
                PartPlacement part = body[(int)WearRig.PartOf(layer, Facing4.Front)];
                PartPlacement placed = WearRig.Place(layer, Facing4.Front, HeadKind.Front, body);
                Assert.AreEqual(part.X, placed.X, Eps, layer.ToString());
                Assert.AreEqual(part.Y, placed.Y, Eps, layer.ToString());
                Assert.AreEqual(part.Rotation, placed.Rotation, Eps, layer.ToString());
                Assert.AreEqual(part.ScaleX, placed.ScaleX, Eps, layer.ToString());
                Assert.AreEqual(part.ScaleY, placed.ScaleY, Eps, layer.ToString());
            }
        }

        [Test]
        public void MirroredFrontHead_KeepsTheEarringOnTheSameEar()
        {
            PartPlacement[] body = Solve(FigurePose.Neutral.With(headTurn: 1), Facing4.Right);
            HeadKind view = FigureRig.HeadSprite(Facing4.Right, 1, out _);
            Assert.AreEqual(HeadKind.Front, view);
            Assert.AreEqual(-1f, body[(int)FigurePart.Head].ScaleX, "the mirrored head");

            PartPlacement ear = WearRig.Place(WearLayer.LeftEar, Facing4.Right, view, body);
            PartPlacement cap = WearRig.Place(WearLayer.Crown, Facing4.Right, view, body);

            Assert.AreEqual(1f, ear.ScaleX);
            Assert.AreEqual(-1f, cap.ScaleX, "a cap is symmetric, so it may follow the head");
        }

        [Test]
        public void Beads_HangDown_WhateverTheArmDoes()
        {
            PartPlacement[] hanging = Solve(FigurePose.Neutral, Facing4.Front);
            PartPlacement[] raised = Solve(FigurePose.Neutral.With(farArm: 170), Facing4.Front);

            PartPlacement armDown = hanging[(int)FigurePart.FarArm];
            PartPlacement armUp = raised[(int)FigurePart.FarArm];
            PartPlacement beadsDown = WearRig.Place(WearLayer.LeftHand, Facing4.Front, HeadKind.Front, hanging);
            PartPlacement beadsUp = WearRig.Place(WearLayer.LeftHand, Facing4.Front, HeadKind.Front, raised);

            Assert.Less(beadsDown.Y, armDown.Y, "the hand is below the shoulder");
            Assert.AreEqual(HandUnits * armDown.ScaleY, armDown.Y - beadsDown.Y, 0.5f);
            Assert.Greater(beadsUp.Y, armUp.Y, "hands up puts the hand above the shoulder");
            Assert.AreEqual(0f, beadsDown.Rotation, Eps);
            Assert.AreEqual(0f, beadsUp.Rotation, Eps, "the beads still hang straight down");
            Assert.AreEqual(1f, beadsUp.ScaleX);
            Assert.AreEqual(1f, beadsUp.ScaleY);
        }

        [Test]
        public void Beads_LieFlat_AfterTheFall()
        {
            var fallen = new FigurePose(-84, -88, 175, 195, lean: Lying);
            PartPlacement[] body = Solve(fallen, Facing4.Left);

            PartPlacement beads = WearRig.Place(WearLayer.LeftHand, Facing4.Left, HeadKind.Side, body);

            Assert.AreEqual(body[(int)FigurePart.Torso].Rotation, beads.Rotation, Eps);
            Assert.AreEqual(Lying, Math.Abs(beads.Rotation), 1f);
        }

        [Test]
        public void Beads_HangFromTheHandOfTheirArm_InBothSideViews()
        {
            var pose = new FigurePose(nearArm: 30, farArm: -30);

            foreach (Facing4 f in new[] { Facing4.Left, Facing4.Right })
            {
                PartPlacement[] body = Solve(pose, f);
                PartPlacement arm = body[(int)WearRig.PartOf(WearLayer.LeftHand, f)];
                PartPlacement beads = WearRig.Place(WearLayer.LeftHand, f, HeadKind.Side, body);

                float dx = beads.X - arm.X;
                float dy = beads.Y - arm.Y;
                Assert.AreEqual(HandUnits, (float)Math.Sqrt(dx * dx + dy * dy), 0.01f, f.ToString());
            }
        }

        [Test]
        public void Place_AllocatesNothing()
        {
            PartPlacement[] body = Solve(FigurePose.Neutral.With(nearArm: 30, farArm: -20), Facing4.Left);
            var layers = (WearLayer[])Enum.GetValues(typeof(WearLayer));
            float sink = 0f;
            Action place = () =>
            {
                foreach (WearLayer layer in layers)
                {
                    WearRig.TryView(layer, Facing4.Left, 0, out HeadKind view);
                    sink += WearRig.Place(layer, Facing4.Left, view, body).X;
                    sink += WearRig.OrderOffset(layer);
                }
            };
            place();

            long allocated = Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++) place();
            });

            Assert.AreEqual(0L, allocated);
            Assert.AreNotEqual(float.NaN, sink);
        }
    }
}
