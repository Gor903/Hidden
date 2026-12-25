using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class ActorLayerTests
    {
        const ulong Seed = 7;
        const int Width = 1080;
        const int Height = 1920;
        const float Tick = 1f / 60f;
        const float Eps = 1e-3f;
        const int WalkTicks = 4000;
        const int WarmUp = 120;
        const int Measured = 240;
        const int FadeTicks = 30;
        const int BadgeTicks = 30;
        const int LoseSightTicks = 400;
        const int ChaseTicks = 2000;
        const float AmberRatio = 0.5f;
        const float DegreeEps = 0.1f;

        GameController controller;
        ActorLayer actors;

        [SetUp]
        public void OpenAndStart()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            actors = Object.FindAnyObjectByType<ActorLayer>();
            controller.UseFixedScreen(Width, Height);
            controller.Boot();
            controller.StartAttempt(Seed);
            controller.Advance(Vec2.Zero, Tick);
        }

        Transform[] Persons()
        {
            var list = new List<Transform> { actors.transform.Find("Player") };
            for (int i = 0; i < controller.Sim.Officers.Count; i++) list.Add(actors.transform.Find("Officer" + i));
            return list.ToArray();
        }

        static int OrderOf(Transform person) => person.Find("Figure").GetComponent<SortingGroup>().sortingOrder;

        [Test]
        public void Figures_StandOnTheSimPosition()
        {
            StealthSim sim = controller.Sim;
            AssertAt(actors.transform.Find("Player"), sim.PlayerPosition);
            for (int i = 0; i < sim.Officers.Count; i++) AssertAt(actors.transform.Find("Officer" + i), sim.Officers[i].Pose.Position);
        }

        static void AssertAt(Transform person, Vec2 position)
        {
            Assert.IsNotNull(person);
            Assert.AreEqual(position.X, person.localPosition.x, Eps);
            Assert.AreEqual(position.Y, person.localPosition.y, Eps);
            Assert.AreEqual(Vector3.zero, person.Find("Figure").localPosition, "the feet are the figure's origin");
        }

        [Test]
        public void LowerOnTheMap_DrawsInFront()
        {
            Transform[] persons = Persons();
            Assert.GreaterOrEqual(persons.Length, 2);
            int compared = 0;
            foreach (Transform a in persons)
            {
                foreach (Transform b in persons)
                {
                    if (a.localPosition.y >= b.localPosition.y - 0.05f) continue;
                    Assert.Greater(OrderOf(a), OrderOf(b), a.name + " stands lower than " + b.name);
                    compared++;
                }
            }
            Assert.Greater(compared, 0, "the seed has no two figures at different heights");
        }

        [Test]
        public void Figures_DrawAboveWallsAndBelowBadges()
        {
            int walls = Object.FindAnyObjectByType<LevelView>().GetComponentsInChildren<SpriteRenderer>().Max(r => r.sortingOrder);
            Transform[] persons = Persons();
            int highestFigure = persons.Max(OrderOf);

            foreach (Transform person in persons)
            {
                Assert.Greater(OrderOf(person), walls, person.name + " must draw over every wall and crate");
                Assert.Greater(person.Find("Badge").GetComponent<SpriteRenderer>().sortingOrder, highestFigure, person.name + " badge");
            }
        }

        [Test]
        public void AfterTheOutcome_TheFigureStillMoves()
        {
            controller.StartAttempt(Seed, 1);
            Cell exit = controller.Level.Map.Exits[0];
            ScriptedWalk.WalkTo(controller, exit, WalkTicks, Tick);
            Assert.AreNotEqual(Outcome.Playing, controller.Sim.Outcome, "the scripted walk should end the attempt");

            Transform head = actors.transform.Find("Player/Figure/Head");
            for (int i = 0; i < 40; i++) controller.Advance(Vec2.Zero, Tick);
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int i = 0; i < 90; i++)
            {
                controller.Advance(Vec2.Zero, Tick);
                low = Mathf.Min(low, head.localPosition.y);
                high = Mathf.Max(high, head.localPosition.y);
            }

            Assert.Greater(high - low, 0.1f, "the end pose is frozen behind the panel");
        }

        [Test]
        public void LensColour_FollowsTheOfficersState()
        {
            var view = new ViewConfig();
            var lens = actors.transform.Find("Officer0/Figure/Lens").GetComponent<SpriteRenderer>();
            AssertSameHue(view.calm, lens.color);

            AlertTheOfficer();

            AssertSameHue(view.alert, lens.color);
        }

        [Test]
        public void Zones_AreGreenInFocusAndOrangeAtTheSides()
        {
            var view = new ViewConfig();

            AssertSameHue(view.focusZone, TintOf("OfficerCone0"));
            AssertSameHue(view.focusZone, TintOf("CameraCone0"));
            AssertSameHue(view.peripheryZone, TintOf("OfficerLeftWing0"));
            AssertSameHue(view.peripheryZone, TintOf("OfficerRightWing0"));
            Assert.Greater(view.focusZone.g, view.focusZone.r, "the focus reads as green");
            Assert.Greater(view.peripheryZone.r, view.peripheryZone.g, "the periphery reads as orange");
        }

        [Test]
        public void Zones_KeepTheirColoursWhileSuspicious_AndTurnRedOnAlert()
        {
            var view = new ViewConfig();
            SetCameraMeter(0, new StealthConfig().suspicion.suspiciousAt);
            controller.Advance(Vec2.Zero, 0f);
            AssertSameHue(view.focusZone, TintOf("CameraCone0"));

            AlertTheOfficer();

            foreach (string zone in new[] { "OfficerCone0", "OfficerLeftWing0", "OfficerRightWing0" })
                AssertSameHue(view.alert, TintOf(zone));
        }

        [Test]
        public void OfficerZones_KeepTheirColoursWhileSuspicious()
        {
            var view = new ViewConfig();
            MakeTheOfficerSuspicious();
            controller.Advance(Vec2.Zero, 0f);

            Assert.AreEqual(OfficerState.Suspicious, controller.Sim.Officers[0].State);
            AssertSameHue(view.focusZone, TintOf("OfficerCone0"));
            AssertSameHue(view.peripheryZone, TintOf("OfficerLeftWing0"));
            AssertSameHue(view.peripheryZone, TintOf("OfficerRightWing0"));
        }

        [Test]
        public void ACameraCone_TurnsRedOnceAlarmed()
        {
            SetCameraMeter(0, new StealthConfig().suspicion.alertAt);
            controller.Advance(Vec2.Zero, 0f);

            AssertSameHue(new ViewConfig().alert, TintOf("CameraCone0"));
        }

        // A stand-in just outside the focus lets only the periphery see, which is how the officer gets his "?".
        void MakeTheOfficerSuspicious()
        {
            Officer officer = controller.Sim.Officers[0];
            ViewField field = new StealthConfig().officer.View();
            float beside = (field.Focus.HalfAngle + field.Peripheral.HalfAngle) / 2f;
            for (int i = 0; i < ChaseTicks && officer.State != OfficerState.Suspicious; i++)
            {
                var pose = officer.Pose;
                Vec2 standIn = controller.Sim.PlayerPosition;
                foreach (float side in new[] { 1f, -1f })
                {
                    Vec2 point = pose.Position + Vec2.FromDegrees(pose.Facing + side * beside) * 1.5f;
                    if (Vision.Exposure(controller.Level.Map, pose, field, point, 1f) > 0f) standIn = point;
                }
                officer.Tick(standIn, 1f, Tick);
            }
            Assert.AreEqual(OfficerState.Suspicious, officer.State, "the officer should be made to wonder");
        }

        // Each shape is a fan of ray ends, so its first and last ray are its two edges.
        [Test]
        public void Wings_FillThePeripheryEitherSideOfTheFocus()
        {
            ViewField field = new StealthConfig().officer.View();
            float facing = controller.Sim.Officers[0].Pose.Facing;

            AssertSpans("OfficerCone0", facing - field.Focus.HalfAngle, facing + field.Focus.HalfAngle);
            AssertSpans("OfficerLeftWing0", facing + field.Focus.HalfAngle, facing + field.Peripheral.HalfAngle);
            AssertSpans("OfficerRightWing0", facing - field.Peripheral.HalfAngle, facing - field.Focus.HalfAngle);

            SpriteRenderer[] level = Object.FindAnyObjectByType<LevelView>().GetComponentsInChildren<SpriteRenderer>();
            int[] shadows = level.Where(r => r.name == "Shadow").Select(r => r.sortingOrder).ToArray();
            int[] tops = level.Where(r => r.name == "Top").Select(r => r.sortingOrder).ToArray();
            Assert.Greater(shadows.Length, 0, "the seed has no shadow tiles to compare with");
            Assert.Greater(tops.Length, 0, "the seed has no wall tops to compare with");

            foreach (string wing in new[] { "OfficerLeftWing0", "OfficerRightWing0" })
            {
                int order = actors.transform.Find(wing).GetComponent<MeshRenderer>().sortingOrder;
                Assert.Greater(order, shadows.Max(), wing + " must draw over the shadow tiles");
                Assert.Less(order, tops.Min(), wing + " must draw under the wall tops");
                Assert.Less(TintOf(wing).a, TintOf("OfficerCone0").a, wing + " is fainter than the focus");
            }
        }

        [Test]
        public void ACamera_DrawsNoWings()
        {
            Assert.IsNotNull(actors.transform.Find("CameraCone0"));
            Assert.IsNull(actors.transform.Find("CameraLeftWing0"), "a lens has a hard edge");
            Assert.IsNull(actors.transform.Find("CameraRightWing0"), "a lens has a hard edge");
        }

        void AlertTheOfficer()
        {
            controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
            controller.Advance(Vec2.Zero, Tick);
        }

        void AssertSpans(string zone, float from, float to)
        {
            Vector3[] points = actors.transform.Find(zone).GetComponent<MeshFilter>().sharedMesh.vertices;
            Assert.AreEqual(0f, Angles.Delta(from, AngleTo(points[0], points[1])), DegreeEps, zone + " first edge");
            Assert.AreEqual(0f, Angles.Delta(to, AngleTo(points[0], points[points.Length - 1])), DegreeEps, zone + " last edge");
        }

        static float AngleTo(Vector3 from, Vector3 to) => new Vec2(to.x - from.x, to.y - from.y).AngleDegrees;

        static void AssertSameHue(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, Eps);
            Assert.AreEqual(expected.g, actual.g, Eps);
            Assert.AreEqual(expected.b, actual.b, Eps);
        }

        Color TintOf(string zone)
        {
            var block = new MaterialPropertyBlock();
            actors.transform.Find(zone).GetComponent<MeshRenderer>().GetPropertyBlock(block);
            return block.GetColor(ConeView.TintProperty);
        }

        [Test]
        public void Refresh_AllocatesNothing()
        {
            StealthSim sim = controller.Sim;
            for (int i = 0; i < WarmUp; i++) controller.Advance(Vec2.Zero, Tick);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Measured; i++) actors.Refresh(sim, Tick);
            });

            Assert.AreEqual(0L, bytes);
        }
    
        void Ticks(int count)
        {
            for (int i = 0; i < count; i++) controller.Advance(Vec2.Zero, Tick);
        }

        void HideInShadow()
        {
            Assert.IsTrue(ScriptedWalk.TryNearestShadow(controller.Level.Map, Cell.Of(controller.Sim.PlayerPosition), out Cell shadow));
            Assert.IsTrue(ScriptedWalk.WalkTo(controller, shadow, WalkTicks, Tick), "the scripted walk should reach the shadow");
            Ticks(FadeTicks);
        }

        static SpriteRenderer Badge(Transform person) => person.Find("Badge").GetComponent<SpriteRenderer>();

        [Test]
        public void Hidden_ShowsTheHiddenLook()
        {
            HideInShadow();

            Assert.IsTrue(controller.Sim.Hidden, "the setup must really hide the player");
            Assert.AreEqual(FigureClip.Hide, actors.PlayerClip);
            Assert.IsTrue(actors.transform.Find("Player/Figure/Outline").GetComponent<SpriteRenderer>().enabled, "the dashed box shows");
            Assert.Less(actors.transform.Find("Player/Figure/Torso").GetComponent<SpriteRenderer>().color.r, 0.9f, "the figure darkens");
        }

        [Test]
        public void MovingInShadow_DropsTheHiddenLook()
        {
            HideInShadow();
            for (int i = 0; i < 3; i++) controller.Advance(new Vec2(0.5f, 0f), Tick);

            Assert.IsTrue(controller.Sim.InShadow);
            Assert.IsFalse(controller.Sim.Hidden, "moving in shadow is not hiding");
            Assert.AreNotEqual(FigureClip.Hide, actors.PlayerClip);
            for (int i = 0; i < FadeTicks; i++) controller.Advance(new Vec2(0.5f, 0f), Tick);
            Assert.IsFalse(actors.transform.Find("Player/Figure/Outline").GetComponent<SpriteRenderer>().enabled);
        }

        [Test]
        public void OfficerAlert_ShowsTheExclamationMark()
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(officer.Pose.Position);
            Ticks(BadgeTicks);

            Assert.AreEqual(OfficerState.Alert, officer.State);
            SpriteRenderer badge = Badge(actors.transform.Find("Officer0"));
            Assert.IsTrue(badge.enabled);
            Assert.AreEqual("badgeAlert", badge.sprite.name);
        }

        [Test]
        public void OfficerSuspicious_ShowsTheQuestionMark()
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(officer.Pose.Position);
            int guard = 0;
            while (officer.State != OfficerState.Suspicious && guard++ < LoseSightTicks) Ticks(1);
            Assert.AreEqual(OfficerState.Suspicious, officer.State, "the lost alert should turn into a search");

            Ticks(BadgeTicks);

            Assert.AreEqual(OfficerState.Suspicious, officer.State);
            SpriteRenderer badge = Badge(actors.transform.Find("Officer0"));
            Assert.IsTrue(badge.enabled);
            Assert.AreEqual("badgeQuestion", badge.sprite.name);
        }

        [Test]
        public void OfficerCatching_PlaysTheCatchClip()
        {
            // A hidden player cannot be shot, so the officer walks right into it.
            HideInShadow();
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            int guard = 0;
            while (controller.Sim.Outcome == Outcome.Playing && guard++ < ChaseTicks) Ticks(1);
            Assert.AreEqual(Outcome.Caught, controller.Sim.Outcome, "the alerted officer should reach the player");
            Ticks(FadeTicks);

            Assert.IsTrue(officer.Catches(controller.Sim.PlayerPosition));
            Assert.AreEqual(FigureClip.Catch, actors.OfficerClip(0));
        }

        // The player stands still at the start, so the alarm brings the officer to a clear shot.
        void LetHimAim()
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            int guard = 0;
            while (!officer.Aiming && guard++ < ChaseTicks) Ticks(1);
            Assert.IsTrue(officer.Aiming, "the alerted officer should get the player in his focus");
        }

        void LetHimShoot()
        {
            LetHimAim();
            int guard = 0;
            while (controller.Sim.Outcome == Outcome.Playing && guard++ < ChaseTicks) Ticks(1);
            Assert.AreEqual(Outcome.Shot, controller.Sim.Outcome);
        }

        SpriteRenderer Drawn(string path) => actors.transform.Find(path).GetComponent<SpriteRenderer>();

        [Test]
        public void OfficerAiming_ShowsTheGun_AndOnlyThen()
        {
            Assert.IsFalse(Drawn("Officer0/Figure/FarArm/Barrel").enabled);
            LetHimAim();

            Assert.AreEqual(FigureClip.Aim, actors.OfficerClip(0));
            Assert.IsTrue(Drawn("Officer0/Figure/FarArm/Barrel").enabled);
            Assert.IsTrue(Drawn("Officer0/Figure/FarArm/Grip").enabled);
            Assert.IsNull(actors.transform.Find("Player/Figure/FarArm/Barrel"), "the prisoner carries no gun");

            // One tick with the player out of sight breaks the aim.
            controller.Sim.Officers[0].Tick(controller.Sim.PlayerPosition, 0f, Tick);
            actors.Refresh(controller.Sim, Tick);

            Assert.IsFalse(Drawn("Officer0/Figure/FarArm/Barrel").enabled, "the gun is put away once he loses the player");
            Assert.IsFalse(Drawn("Officer0/Figure/FarArm/Grip").enabled);
        }

        [Test]
        public void AShot_FlashesAndStreaksToThePlayer_ThenFades()
        {
            controller.StartAttempt(Seed, 1);
            Assert.IsFalse(Drawn("Tracer").enabled);
            LetHimShoot();

            Assert.IsTrue(Drawn("Flash").enabled);
            Assert.IsTrue(Drawn("Tracer").enabled);
            Bounds streak = Drawn("Tracer").bounds;
            Vector3 player = actors.transform.Find("Player").position;
            Vector3 officer = actors.transform.Find("Officer0").position;
            Assert.AreEqual((player.x + officer.x) / 2f, streak.center.x, 0.6f);
            Assert.Greater(streak.center.y, Mathf.Min(player.y, officer.y));

            Ticks(FadeTicks);
            Assert.IsFalse(Drawn("Flash").enabled);
            Assert.IsFalse(Drawn("Tracer").enabled);
            Assert.AreEqual(FigureClip.Aim, actors.OfficerClip(0));
        }

        [Test]
        public void AShotPlayer_FallsAndThePanelSaysShot()
        {
            controller.StartAttempt(Seed, 1);
            LetHimShoot();
            Transform head = actors.transform.Find("Player/Figure/Head");
            Assert.AreEqual(FigureClip.Down, actors.PlayerClip);
            float standing = head.localPosition.y;
            Ticks(FadeTicks + FadeTicks);

            Assert.Less(head.localPosition.y, standing * 0.25f, "the player lies down");
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf, "the pool is seen before the panel");
            Ticks(Mathf.CeilToInt(new ViewConfig().shotPanelDelaySeconds / Tick));
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            Assert.AreEqual(Strings.Get(Strings.Key.Shot), Title());

            controller.StartAttempt(Seed);
            controller.Hud.Show(Outcome.Caught);
            Assert.AreEqual(Strings.Get(Strings.Key.Caught), Title());
        }

        int HeartsShowing(Color colour)
        {
            int count = 0;
            for (int i = 0; i < controller.Hud.HeartCount; i++)
                if (controller.Hud.HeartColour(i) == colour) count++;
            return count;
        }

        int RedHearts() => HeartsShowing(new ViewConfig().lifeLeft);

        int GreyHearts() => HeartsShowing(new ViewConfig().lifeLost);

        void WaitOutTheStun() => Ticks(Mathf.CeilToInt(new StealthConfig().lives.shockStunSeconds / Tick) + 5);

        [Test]
        public void ALostLife_ReturnsToTheStart_AndTheHeartsCountDown()
        {
            Assert.AreEqual(3, controller.Hud.HeartCount);
            Assert.AreEqual(3, RedHearts());
            StealthSim first = controller.Sim;
            Vec2 start = first.PlayerPosition;
            LetHimShoot();

            Assert.AreEqual(2, controller.Run.Lives);
            Assert.AreEqual(2, RedHearts());
            Assert.AreEqual(1, GreyHearts());
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf, "a lost life is not the end of the run");

            WaitOutTheStun();

            Assert.AreNotSame(first, controller.Sim);
            Assert.AreEqual(Seed, controller.Level.Seed, "the same layout comes back");
            Assert.AreEqual(Outcome.Playing, controller.Sim.Outcome);
            Assert.AreEqual(start.X, controller.Sim.PlayerPosition.X, Eps);
            Assert.AreEqual(start.Y, controller.Sim.PlayerPosition.Y, Eps);
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf);
            Assert.AreEqual(2, RedHearts());
            Assert.AreEqual(1, GreyHearts());
        }

        [Test]
        public void TheHearts_NeverSwallowATouch()
        {
            Assert.AreEqual(3, controller.Hud.HeartCount);
            foreach (UnityEngine.UI.Graphic heart in controller.Hud.HeartRow.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                Assert.IsFalse(heart.raycastTarget, heart.name + " would swallow a touch meant for the stick");
        }

        [Test]
        public void Restart_GivesFullLives()
        {
            LetHimShoot();
            WaitOutTheStun();
            Assert.AreEqual(2, controller.Run.Lives);

            controller.Restart();

            Assert.AreEqual(3, controller.Run.Lives);
            Assert.AreEqual(3, RedHearts());
            Assert.AreEqual(0, GreyHearts());
        }

        string Title() => controller.Hud.CaughtPanel.transform.Find("Title").GetComponent<UnityEngine.UI.Text>().text;

        [TestCase(1)]
        [TestCase(3)]
        public void AShot_AllocatesNothing(int lives)
        {
            controller.StartAttempt(Seed, lives);
            LetHimShoot();
            StealthSim sim = controller.Sim;
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Measured; i++) actors.Refresh(sim, Tick);
            }));
        }

        [Test]
        public void TheTaser_IsYellow_AndTheGunIsNot()
        {
            var view = new ViewConfig();
            LetHimAim();
            AssertSameHue(view.taser, Drawn("Officer0/Figure/FarArm/Barrel").color);
            AssertSameHue(view.taser, Drawn("Officer0/Figure/FarArm/Grip").color);
            Vector3 taser = actors.transform.Find("Officer0/Figure/FarArm/Barrel").localScale;

            controller.StartAttempt(Seed, 1);
            LetHimAim();
            AssertSameHue(view.gun, Drawn("Officer0/Figure/FarArm/Barrel").color);
            AssertSameHue(view.gun, Drawn("Officer0/Figure/FarArm/Grip").color);
            Vector3 gun = actors.transform.Find("Officer0/Figure/FarArm/Barrel").localScale;
            Assert.Less(taser.y, gun.y, "the taser is the shorter weapon");
            Assert.Greater(taser.x, gun.x, "and the stubbier one");
        }

        static IEnumerable<SpriteRenderer> Named(Transform parent, string prefix) =>
            parent.Cast<Transform>().Where(t => t.name.StartsWith(prefix)).Select(t => t.GetComponent<SpriteRenderer>());

        static Bounds Union(IEnumerable<SpriteRenderer> renderers)
        {
            Bounds all = default;
            bool first = true;
            foreach (SpriteRenderer r in renderers)
            {
                if (first) all = r.bounds;
                else all.Encapsulate(r.bounds);
                first = false;
            }
            return all;
        }

        [Test]
        public void AShock_DrawsABoltToThePlayer_ThenArcsUntilHeIsBack()
        {
            var view = new ViewConfig();
            LetHimShoot();

            Assert.AreEqual(Weapon.Taser, controller.Run.Weapon);
            Assert.AreEqual(FigureClip.Shocked, actors.PlayerClip);
            Assert.IsFalse(Drawn("Tracer").enabled, "a taser leaves no streak");
            Assert.IsFalse(Drawn("Flash").enabled, "a taser has no muzzle flash");

            SpriteRenderer[] bolt = Named(actors.transform, "Bolt").Where(r => r.enabled).ToArray();
            Assert.Greater(bolt.Length, 1, "the bolt is not drawn");
            Bounds reach = Union(bolt);
            Vector3 chest = actors.transform.Find("Player").position + Vector3.up * (45f * view.anim.figureHeight / 78f);
            Assert.LessOrEqual(reach.SqrDistance(chest), 0.1f * 0.1f, "the bolt misses the player");
            Vector3 hand = actors.transform.Find("Officer0/Figure/FarArm/Barrel").position;
            Assert.LessOrEqual(reach.SqrDistance(hand), 0.5f * 0.5f, "the bolt does not start at the weapon");
            AssertSameHue(view.shock, bolt[0].color);

            SpriteRenderer[] arcs = Named(actors.transform, "Arc").Where(r => r.enabled).ToArray();
            Assert.Greater(arcs.Length, 0, "no arcs on the player");
            float cell = view.anim.figureHeight / 78f;
            Vector3 middle = actors.transform.Find("Player").position + Vector3.up * (view.anim.arcMiddleUnits * cell);
            Bounds around = Union(arcs);
            Assert.LessOrEqual(around.SqrDistance(middle), 0.05f * 0.05f);
            Assert.LessOrEqual(around.extents.x, view.anim.arcReachX * cell + 0.1f, "the arcs stray off the body");
            Assert.LessOrEqual(around.extents.y, view.anim.arcReachY * cell + 0.1f, "the arcs stray off the body");
            Assert.Greater(around.size.y, view.anim.figureHeight * 0.6f, "the arcs cover the body from head to feet");
            Assert.Greater(around.size.x, view.anim.arcReachX * cell, "the arcs reach past the torso");
            Assert.Greater(Named(actors.transform, "GlowArc").Count(r => r.enabled), 0, "no glow under the arcs");
            Assert.Greater(Named(actors.transform, "GlowBolt").Count(r => r.enabled), 0, "no glow under the bolt");

            Ticks(Mathf.CeilToInt(view.anim.boltSeconds / Tick) + 2);
            Assert.AreEqual(0, Named(actors.transform, "Bolt").Count(r => r.enabled), "the bolt is brief");
            Assert.Greater(Named(actors.transform, "Arc").Count(r => r.enabled), 0, "the arcs go on while he is stunned");

            WaitOutTheStun();
            Assert.AreEqual(0, Named(actors.transform, "Arc").Count(r => r.enabled), "the arcs end when he is back");
            Assert.AreNotEqual(FigureClip.Shocked, actors.PlayerClip);
        }

        [Test]
        public void TheLastShot_StainsTheChestAndPoolsUnderTheBody()
        {
            var view = new ViewConfig();
            AnimConfig anim = view.anim;
            controller.StartAttempt(Seed, 1);
            LetHimShoot();
            Transform player = actors.transform.Find("Player");
            SpriteRenderer stain = Drawn("Player/Figure/Torso/Stain");
            SpriteRenderer pool = Drawn("Player/Pool");
            Assert.IsNull(actors.transform.Find("Officer0/Figure/Torso/Stain"), "only the prisoner bleeds");
            Assert.IsNull(actors.transform.Find("Officer0/Pool"));

            Assert.IsTrue(stain.enabled);
            AssertSameHue(view.bloodStain, stain.color);
            float standingHeight = stain.transform.position.y - player.position.y;
            Assert.Greater(standingHeight, anim.figureHeight * 0.3f, "the stain is on the chest");
            Assert.Less(standingHeight, anim.figureHeight);
            Assert.IsFalse(pool.enabled, "the pool starts once he is down");

            Ticks(Mathf.CeilToInt((anim.downSeconds + anim.poolSeconds * 0.5f) / Tick));
            Assert.IsTrue(pool.enabled);
            float growing = pool.transform.localScale.x;
            Assert.Greater(growing, 0f);
            Assert.Less(growing, anim.poolWidth - Eps, "the pool is still growing");

            Ticks(Mathf.CeilToInt(anim.poolSeconds / Tick) + 30);
            AssertSameHue(view.bloodPool, pool.color);
            Assert.AreEqual(anim.poolWidth, pool.transform.localScale.x, Eps);
            Assert.AreEqual(anim.poolWidth * anim.ringSquash, pool.transform.localScale.y, Eps);
            Assert.AreEqual(stain.transform.position.x, pool.transform.position.x, Eps, "the pool spreads from the wound");
            Assert.AreEqual(player.position.y, pool.transform.position.y, Eps, "and lies on the floor");
            Assert.Less(stain.transform.position.y - player.position.y, standingHeight * 0.5f, "the stain fell with the body");
            Assert.AreEqual(anim.stainUnits, stain.transform.localScale.x, Eps);
            Assert.Less(pool.sortingOrder, OrderOf(player), "the body lies on the pool");
            Assert.Greater(pool.sortingOrder, Drawn("Player/Blob").sortingOrder);

            Ticks(60);
            Assert.AreEqual(anim.poolWidth, pool.transform.localScale.x, Eps, "the pool stops growing");
        }

        [Test]
        public void AShock_DrawsNoBlood()
        {
            LetHimShoot();
            Ticks(FadeTicks);

            Assert.IsFalse(Drawn("Player/Figure/Torso/Stain").enabled);
            Assert.IsFalse(Drawn("Player/Pool").enabled);
        }

        [Test]
        public void AShockedPlayer_StaysOnHisFeet_AndFacesTheViewer()
        {
            LetHimShoot();
            Transform head = actors.transform.Find("Player/Figure/Head");
            float standing = head.localPosition.y;
            Ticks(FadeTicks);

            Assert.AreEqual(FigureClip.Shocked, actors.PlayerClip);
            Assert.Greater(head.localPosition.y, standing * 0.8f, "a shock does not knock him down");
        }

        void SetCameraMeter(int index, float value)
        {
            WallCamera camera = controller.Sim.Cameras[index];
            object meter = typeof(WallCamera).GetField("meter", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(camera);
            typeof(SuspicionMeter).GetMethod("Set").Invoke(meter, new object[] { value });
            for (int i = 0; i < BadgeTicks; i++) actors.Refresh(controller.Sim, Tick);
        }

        static float LedRedness(Transform camera)
        {
            Color c = camera.Find("Body/Led").GetComponent<SpriteRenderer>().color;
            return c.g / c.r;
        }

        [Test]
        public void CameraCalm_HasNoBadgeAndARedLed()
        {
            SetCameraMeter(0, 0f);
            Transform camera = actors.transform.Find("Camera0");

            Assert.IsFalse(Badge(camera).enabled);
            Assert.Less(LedRedness(camera), AmberRatio);
        }

        [Test]
        public void CameraSuspicious_ShowsAQuestionAndAnAmberLed()
        {
            SetCameraMeter(0, new StealthConfig().suspicion.suspiciousAt);
            Transform camera = actors.transform.Find("Camera0");

            Assert.IsTrue(Badge(camera).enabled);
            Assert.AreEqual("badgeQuestion", Badge(camera).sprite.name);
            Assert.Greater(LedRedness(camera), AmberRatio);
        }

        [Test]
        public void CameraAlarmed_ShowsAnExclamationAndARedLed()
        {
            SetCameraMeter(0, new StealthConfig().suspicion.alertAt);
            Transform camera = actors.transform.Find("Camera0");

            Assert.IsTrue(Badge(camera).enabled);
            Assert.AreEqual("badgeAlert", Badge(camera).sprite.name);
            Assert.Less(LedRedness(camera), AmberRatio);
        }

        static readonly string[] EveryLayer = System.Enum.GetNames(typeof(WearLayer));

        // One item for every layer that is not skin.
        static readonly string[] AllWorn =
        {
            "skin_tone_4", "outfit_guard", "cap_gold", "extra_gold_chain", "extra_gold_bracelet", "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses",
        };

        static Look LookOf(params string[] ids)
        {
            Look look = Look.Default;
            foreach (string id in ids)
            {
                Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
                look = look.With(item);
            }
            return look;
        }

        SpriteRenderer Worn(string layer)
        {
            Transform found = actors.transform.Find("Player/Figure/" + layer);
            Assert.IsNotNull(found, "the player has no layer " + layer);
            return found.GetComponent<SpriteRenderer>();
        }

        void AssertShows(string layer, string sprite)
        {
            Assert.IsTrue(Worn(layer).enabled, layer + " is not shown");
            Assert.AreEqual(sprite, Worn(layer).sprite.name);
        }

        [Test]
        public void Wear_ChangesTheLookAtOnce()
        {
            Assert.AreEqual("outfit_classic_torsoBack", Drawn("Player/Figure/Torso").sprite.name, "the player starts with his back to the viewer");
            AssertShows("Neck", "skin_tone_1_neckFront");
            Assert.IsFalse(Worn("Crown").enabled, "no cap to begin with");

            // No tick in between: the figure behind the shop must be right before the next frame.
            actors.Wear(LookOf(AllWorn));

            Assert.AreEqual("outfit_guard_torsoBack", Drawn("Player/Figure/Torso").sprite.name);
            Assert.AreEqual("skin_tone_4_headBack", Drawn("Player/Figure/Head").sprite.name);
            AssertShows("NearHand", "skin_tone_4_nearHand");
            AssertShows("Crown", "cap_gold_back");
            AssertShows("Chest", "extra_gold_chain_back");
            AssertShows("RightWrist", "extra_gold_bracelet_any");
            AssertShows("LeftHand", "extra_prayer_beads_any");
            AssertShows("LeftEar", "extra_gold_earring_back");
            Assert.IsFalse(Worn("Face").enabled, "sunglasses are out of sight from behind");
            Assert.AreEqual(Drawn("Player/Figure/Head").transform.localPosition, Worn("Crown").transform.localPosition);

            actors.Wear(LookOf("outfit_ninja"));

            Assert.AreEqual("skin_tone_1_hoodBack", Drawn("Player/Figure/Head").sprite.name);
            foreach (string layer in EveryLayer) Assert.IsFalse(Worn(layer).enabled, layer + " shows on a bare ninja");
        }

        [Test]
        public void WornLayers_FollowTheirBodyPart()
        {
            actors.Wear(LookOf(AllWorn));
            var drawn = new HashSet<string>();
            foreach (Vec2 stick in new[] { new Vec2(1f, 0f), new Vec2(-1f, 0f), new Vec2(0f, 1f), new Vec2(0f, -1f) })
            {
                for (int i = 0; i < 12; i++)
                {
                    controller.Advance(stick, Tick);
                    Transform torso = Drawn("Player/Figure/Torso").transform;
                    Transform head = Drawn("Player/Figure/Head").transform;
                    Assert.AreEqual(torso.localPosition, Worn("Chest").transform.localPosition);
                    Assert.AreEqual(torso.localRotation, Worn("Chest").transform.localRotation);
                    Assert.AreEqual(torso.localScale, Worn("Chest").transform.localScale);
                    Assert.AreEqual(head.localPosition, Worn("Crown").transform.localPosition);
                    Assert.Greater(Worn("Crown").sortingOrder, Drawn("Player/Figure/Head").sortingOrder);
                    Assert.Less(Worn("Neck").sortingOrder, Drawn("Player/Figure/Torso").sortingOrder);
                    drawn.Add(Worn("Crown").sprite.name);
                }
            }
            Assert.AreEqual(3, drawn.Count, "the walk should show the cap from the side, the front and the back");
        }

        [Test]
        public void TheLook_SurvivesALostLifeAndARestart()
        {
            actors.Wear(LookOf("outfit_gold", "cap_red"));
            LetHimShoot();
            WaitOutTheStun();
            Assert.AreEqual(2, controller.Run.Lives);
            StringAssert.StartsWith("outfit_gold_torso", Drawn("Player/Figure/Torso").sprite.name);
            StringAssert.StartsWith("cap_red_", Worn("Crown").sprite.name);

            controller.Restart();

            StringAssert.StartsWith("outfit_gold_torso", Drawn("Player/Figure/Torso").sprite.name);
            StringAssert.StartsWith("cap_red_", Worn("Crown").sprite.name);
            Assert.IsTrue(Worn("Crown").enabled);
        }

        [Test]
        public void WornLayers_DarkenWhenHidden()
        {
            actors.Wear(LookOf(AllWorn));
            HideInShadow();
            Color dark = Drawn("Player/Figure/Torso").color;
            Assert.Less(dark.r, 0.9f, "the setup must really hide the player");
            foreach (string layer in EveryLayer) Assert.AreEqual(dark, Worn(layer).color, layer);

            actors.Wear(LookOf("outfit_ninja", "cap_black"));

            Assert.AreEqual(dark, Drawn("Player/Figure/Torso").color, "a new look stays in the shadow");
            Assert.AreEqual(dark, Worn("Crown").color);
        }

        [Test]
        public void TheOfficer_HasNoWornLayers()
        {
            actors.Wear(LookOf(AllWorn));
            controller.Advance(Vec2.Zero, Tick);

            foreach (string layer in EveryLayer)
            {
                Assert.IsNotNull(Worn(layer));
                Assert.IsNull(actors.transform.Find("Officer0/Figure/" + layer), layer);
            }
        }

        [Test]
        public void Refresh_AllocatesNothing_FullyDressed()
        {
            actors.Wear(LookOf(AllWorn));
            foreach (string layer in new[] { "Neck", "NearHand", "FarHand", "Chest", "RightWrist", "LeftHand", "LeftEar", "Crown" })
                Assert.IsTrue(Worn(layer).enabled, layer + " is not worn, so the count would prove nothing");
            StealthSim sim = controller.Sim;
            for (int i = 0; i < WarmUp; i++) controller.Advance(Vec2.Zero, Tick);
            var sticks = new[] { new Vec2(1f, 0f), new Vec2(0f, 1f), new Vec2(-1f, 0f), new Vec2(0f, -1f) };
            for (int i = 0; i < Measured; i++) Step(sim, sticks, i);

            // Walking in a square turns him through every view, so the sprite swaps are counted too.
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Measured; i++) Step(sim, sticks, i);
            });

            Assert.AreEqual(Outcome.Playing, sim.Outcome, "the walk should not end the attempt");
            Assert.AreEqual(0L, bytes);
        }

        void Step(StealthSim sim, Vec2[] sticks, int i)
        {
            sim.Tick(sticks[i / 10 % sticks.Length], Tick);
            actors.Refresh(sim, Tick);
        }

        [Test]
        public void TheStain_ShowsOverTheChain()
        {
            controller.StartAttempt(Seed, 1);
            actors.Wear(LookOf("extra_gold_chain"));
            LetHimShoot();

            Assert.IsTrue(Worn("Chest").enabled);
            Assert.IsTrue(Drawn("Player/Figure/Torso/Stain").enabled);
            Assert.Greater(Drawn("Player/Figure/Torso/Stain").sortingOrder, Worn("Chest").sortingOrder);
            Assert.Less(Drawn("Player/Figure/Torso/Stain").sortingOrder, Drawn("Player/Figure/Torso").sortingOrder + WearRig.OrdersPerPart);
        }
    }
}
