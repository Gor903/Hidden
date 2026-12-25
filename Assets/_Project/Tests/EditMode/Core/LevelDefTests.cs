using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LevelDefTests
    {
        static CellDef C(int x, int y) => new CellDef { x = x, y = y };

        static RouteDef Route(params CellDef[] corners) => new RouteDef { corners = corners };

        static MountDef Mount(float x, float y, float facing = 0f) => new MountDef { x = x, y = y, facing = facing };

        static string[] Level1Map() => new[]
        {
            "########EE##",
            "#..........#",
            "#..........#",
            "#..####....#",
            "#..####...s#",
            "#..####...s#",
            "#..####.C..#",
            "#..........#",
            "#s........s#",
            "####..##..##",
            "#......#...#",
            "#.CC.......#",
            "#.....C.ss.#",
            "#P....#.ss.#",
            "############",
        };

        static LevelDef Level1() => new LevelDef
        {
            id = "level01",
            map = Level1Map(),
            fallbackSeed = 7,
            slots = new[]
            {
                new EnemySlotDef
                {
                    name = "block",
                    allowed = new[] { "Patrol" },
                    routes = new[]
                    {
                        Route(C(2, 7), C(7, 7), C(7, 12), C(2, 12)),
                        Route(C(2, 7), C(9, 7), C(9, 12), C(2, 12)),
                    },
                },
                new EnemySlotDef
                {
                    name = "watch",
                    allowed = new[] { "Camera" },
                    mounts = new[] { Mount(10.9f, 13.5f, 200f), Mount(10.9f, 7.5f, 170f), Mount(1.1f, 6.5f, 0f), Mount(5.5f, 5.9f, -90f) },
                },
            },
        };

        static string Joined(List<string> problems) => string.Join("\n", problems);

        static void AssertProblem(LevelDef def, string text)
        {
            List<string> problems = def.Validate();
            Assert.IsTrue(Joined(problems).Contains(text), "expected a problem containing '" + text + "' but got:\n" + Joined(problems));
        }

        [Test]
        public void LevelOne_HasNoProblems()
        {
            Assert.AreEqual(0, Level1().Validate().Count, Joined(Level1().Validate()));
        }

        [Test]
        public void ANegativeFastTime_IsAProblem()
        {
            var def = Level1();
            def.fastSeconds = -1f;
            AssertProblem(def, "fastSeconds");
        }

        [TestCase("level-02")]
        [TestCase("Level02")]
        [TestCase("")]
        [TestCase(null)]
        public void AnIdTheSaveCannotHold_IsAProblem(string id)
        {
            var def = Level1();
            def.id = id;
            AssertProblem(def, "id");
        }

        [Test]
        public void NoEnemies_IsValid()
        {
            var def = Level1();
            def.slots = null;
            Assert.AreEqual(0, def.Validate().Count);
        }

        [Test]
        public void MissingMap_IsReported()
        {
            var def = Level1();
            def.map = null;
            AssertProblem(def, "map");
        }

        [Test]
        public void UnevenRows_AreReported_WithoutThrowing()
        {
            var def = Level1();
            def.map[3] = "#..";
            AssertProblem(def, "wide");
        }

        [Test]
        public void UnknownTile_IsReported()
        {
            var def = Level1();
            def.map[3] = "#..####..x.#";
            AssertProblem(def, "'x'");
        }

        [Test]
        public void NoStart_IsReported()
        {
            var def = Level1();
            def.map[13] = "#.....#.ss.#";
            AssertProblem(def, "start");
        }

        [Test]
        public void TwoStarts_AreReported()
        {
            var def = Level1();
            def.map[12] = "#P....C.ss.#";
            AssertProblem(def, "start");
        }

        [Test]
        public void NoExit_IsReported()
        {
            var def = Level1();
            def.map[0] = "############";
            AssertProblem(def, "exit");
        }

        [Test]
        public void UnknownKind_IsReported()
        {
            var def = Level1();
            def.slots[0].allowed = new[] { "Patrol", "Ghost" };
            AssertProblem(def, "Ghost");
        }

        [Test]
        public void EmptyAllowed_IsReported()
        {
            var def = Level1();
            def.slots[0].allowed = new string[0];
            AssertProblem(def, "block");
        }

        [Test]
        public void PatrolWithoutRoutes_IsReported()
        {
            var def = Level1();
            def.slots[0].routes = new RouteDef[0];
            AssertProblem(def, "route");
        }

        [Test]
        public void CameraWithoutMounts_IsReported()
        {
            var def = Level1();
            def.slots[1].mounts = null;
            AssertProblem(def, "mount");
        }

        [Test]
        public void RouteWithOneCorner_IsReported()
        {
            var def = Level1();
            def.slots[0].routes = new[] { Route(C(2, 7)) };
            AssertProblem(def, "corner");
        }

        [Test]
        public void DiagonalLeg_IsReported()
        {
            var def = Level1();
            def.slots[0].routes = new[] { Route(C(2, 7), C(7, 8), C(7, 12), C(2, 12)) };
            AssertProblem(def, "axis");
        }

        [Test]
        public void ClosingLegIsChecked()
        {
            var def = Level1();
            def.slots[0].routes = new[] { Route(C(2, 7), C(7, 7), C(7, 12), C(3, 12)) };
            AssertProblem(def, "axis");
        }

        [Test]
        public void LegThroughAWall_IsReported()
        {
            var def = Level1();
            // Column x=4 holds the wall block between y=8 and y=11.
            def.slots[0].routes = new[] { Route(C(4, 7), C(4, 12), C(2, 12), C(2, 7)) };
            AssertProblem(def, "blocked");
        }

        [Test]
        public void LegThroughACrate_IsReported()
        {
            var def = Level1();
            // The crate is at (8,8), on the way from (8,7) up to (8,12).
            def.slots[0].routes = new[] { Route(C(8, 7), C(8, 12), C(2, 12), C(2, 7)) };
            AssertProblem(def, "blocked");
        }

        [Test]
        public void CornerOutsideTheMap_IsReported()
        {
            var def = Level1();
            def.slots[0].routes = new[] { Route(C(2, 7), C(20, 7), C(20, 12), C(2, 12)) };
            AssertProblem(def, "outside");
        }

        [Test]
        public void RepeatedCorner_IsReported()
        {
            var def = Level1();
            def.slots[0].routes = new[] { Route(C(2, 7), C(2, 7), C(7, 7), C(7, 12)) };
            AssertProblem(def, "same");
        }

        [Test]
        public void MountInAWall_IsReported()
        {
            var def = Level1();
            def.slots[1].mounts = new[] { Mount(0.5f, 0.5f) };
            AssertProblem(def, "blocked");
        }

        [Test]
        public void MountOutsideTheMap_IsReported()
        {
            var def = Level1();
            def.slots[1].mounts = new[] { Mount(-2f, 4f) };
            AssertProblem(def, "outside");
        }

        [Test]
        public void ProblemsNameTheSlot()
        {
            var def = Level1();
            def.slots[1].mounts = new[] { Mount(0.5f, 0.5f) };
            AssertProblem(def, "watch");
        }

        [Test]
        public void SeveralProblems_AreAllReported()
        {
            var def = Level1();
            def.slots[0].allowed = new[] { "Ghost" };
            def.slots[1].mounts = new[] { Mount(0.5f, 0.5f) };
            Assert.GreaterOrEqual(def.Validate().Count, 2);
        }
    }
}
