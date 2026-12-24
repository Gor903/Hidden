using System.Collections.Generic;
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
        public void LensColour_MatchesTheCone()
        {
            Transform officer = actors.transform.Find("Officer0");
            AssertLensMatchesCone(officer, actors.transform.Find("OfficerCone0"));

            controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
            controller.Advance(Vec2.Zero, Tick);

            AssertLensMatchesCone(officer, actors.transform.Find("OfficerCone0"));
            Assert.AreEqual(new ViewConfig().alert.r, officer.Find("Figure/Lens").GetComponent<SpriteRenderer>().color.r, Eps);
        }

        static void AssertLensMatchesCone(Transform officer, Transform cone)
        {
            var block = new MaterialPropertyBlock();
            cone.GetComponent<MeshRenderer>().GetPropertyBlock(block);
            Color tint = block.GetColor(ConeView.TintProperty);
            Color lens = officer.Find("Figure/Lens").GetComponent<SpriteRenderer>().color;
            Assert.AreEqual(tint.r, lens.r, Eps);
            Assert.AreEqual(tint.g, lens.g, Eps);
            Assert.AreEqual(tint.b, lens.b, Eps);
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
    }
}
