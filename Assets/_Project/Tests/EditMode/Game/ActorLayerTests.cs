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

        // Each shape is a fan of ray ends, so its first and last ray are its two edges.
        [Test]
        public void Wings_FillThePeripheryEitherSideOfTheFocus()
        {
            ViewField field = new StealthConfig().officer.View();
            float facing = controller.Sim.Officers[0].Pose.Facing;

            AssertSpans("OfficerCone0", facing - field.Focus.HalfAngle, facing + field.Focus.HalfAngle);
            AssertSpans("OfficerLeftWing0", facing + field.Focus.HalfAngle, facing + field.Peripheral.HalfAngle);
            AssertSpans("OfficerRightWing0", facing - field.Peripheral.HalfAngle, facing - field.Focus.HalfAngle);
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
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            int guard = 0;
            while (controller.Sim.Outcome == Outcome.Playing && guard++ < ChaseTicks) Ticks(1);
            Assert.AreEqual(Outcome.Caught, controller.Sim.Outcome, "the alerted officer should reach the player");
            Ticks(FadeTicks);

            Assert.IsTrue(officer.Catches(controller.Sim.PlayerPosition));
            Assert.AreEqual(FigureClip.Catch, actors.OfficerClip(0));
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
    }
}
