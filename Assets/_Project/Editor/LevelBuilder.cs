using System;
using System.IO;
using Hidden.Core;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Writes the level JSON from code, so the file is never hand-edited and a bad level fails the setup, not the player.
    public static class LevelBuilder
    {
        const string Folder = "Assets/_Project/Levels";
        public const string Level01Path = Folder + "/level01.json";

        // Any seed that generates; it covers the rare roll the generator cannot satisfy.
        const ulong FallbackSeed = 7;
        const float Level01FastSeconds = 30f;

        // Rows are listed top first; P start, E exit, # wall, C crate, s shadow.
        static readonly string[] Level01Map =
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

        public static LevelDef Level01() => new LevelDef
        {
            id = "level01",
            fallbackSeed = FallbackSeed,
            fastSeconds = Level01FastSeconds,
            map = Level01Map,
            slots = new[]
            {
                new EnemySlotDef
                {
                    name = "block",
                    allowed = new[] { "Patrol" },
                    routes = new[]
                    {
                        Route(2, 7, 7, 7, 7, 12, 2, 12),
                        Route(2, 7, 9, 7, 9, 12, 2, 12),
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

        static LevelDef Level02() => new LevelDef
        {
            id = "level02",
            fallbackSeed = FallbackSeed,
            fastSeconds = 45f,
            map = new[]
            {
                "##EE########",
                "#..........#",
                "#....C...s.#",
                "#..##....s.#",
                "#..##......#",
                "######...###",
                "#..........#",
                "#.s..CC....#",
                "#.s.....C..#",
                "#..........#",
                "#####..#####",
                "#......#...#",
                "#.C......s.#",
                "#...C...s.P#",
                "############",
            },
            slots = new[]
            {
                Patrol("hall", Route(3, 5, 9, 5, 9, 8, 3, 8), Route(4, 5, 9, 5, 9, 8, 4, 8)),
                Patrol("upper", Route(6, 10, 9, 10, 9, 13, 6, 13), Route(6, 11, 9, 11, 9, 13, 2, 13, 6, 13)),
                Camera("watch", Mount(1.1f, 8.5f, -30f), Mount(10.9f, 5.5f, 150f), Mount(10.9f, 13.5f, 200f), Mount(10.9f, 3.5f, 190f)),
            },
        };

        static LevelDef Level03() => new LevelDef
        {
            id = "level03",
            fallbackSeed = FallbackSeed,
            fastSeconds = 70f,
            map = new[]
            {
                "#########EE#",
                "#s.....#...#",
                "#...C..#...#",
                "#..........#",
                "#.C....#.C.#",
                "#......#..s#",
                "##..########",
                "#..........#",
                "#..C.ss.C..#",
                "#..........#",
                "########..##",
                "#s.....#...#",
                "#...C..#...#",
                "#P........s#",
                "############",
            },
            slots = new[]
            {
                Patrol("hall", Route(2, 5, 9, 5, 9, 7, 2, 7), Route(4, 5, 9, 5, 9, 7, 4, 7)),
                Patrol("ward", Route(1, 11, 6, 11, 6, 13, 1, 13), Route(3, 9, 6, 9, 6, 11, 3, 11)),
                Patrol("room", Route(8, 11, 10, 11, 10, 13, 8, 13), Route(8, 11, 10, 11, 10, 12, 8, 12)),
                Camera("low", Mount(10.9f, 3.5f, 190f), Mount(6.9f, 3.5f, 190f), Mount(10.9f, 7.5f, 190f)),
            },
        };

        // The first that needs escape items: a guard walks its only corridor and two cameras never look away from it.
        static LevelDef Level04() => new LevelDef
        {
            id = "level04",
            fallbackSeed = FallbackSeed,
            fastSeconds = 45f,
            needs = new[] { new NeedDef { id = "bottle", count = 1 }, new NeedDef { id = "jammer", count = 1 } },
            lures = new[] { new CellDef { x = 1, y = 13 } },
            map = new[]
            {
                "############",
                "#..........#",
                "###.######.#",
                "###.#s...#.#",
                "###.#.C..#.#",
                "###.#.C..#.#",
                "###.#....#.#",
                "###.#......#",
                "###.#....###",
                "###.#.CC.###",
                "###.#.CC.###",
                "###P#....###",
                "#####...s###",
                "#####...s###",
                "#####EE#####",
            },
            slots = new[]
            {
                Patrol("throat", Route(3, 10, 3, 12)),
                Patrol("yard", Route(5, 3, 8, 3, 8, 6, 5, 6), Route(5, 3, 8, 3, 8, 8, 5, 8)),
                Lens("low lens", Mount(3.9f, 9.05f, -108f, 6f)),
                Lens("high lens", Mount(3.1f, 11.25f, -72f, 6f)),
            },
        };

        // In the order they are played, which is the order of the list and of the level numbers.
        public static LevelDef[] All() => new[] { Level01(), Level02(), Level03(), Level04() };

        public static string PathOf(LevelDef def) => Folder + "/" + def.id + ".json";

        public static TextAsset[] Write()
        {
            Directory.CreateDirectory(Folder);
            return Array.ConvertAll(All(), Write);
        }

        static TextAsset Write(LevelDef def)
        {
            var problems = def.Validate();
            if (problems.Count > 0) throw new InvalidOperationException(def.id + " is broken: " + string.Join("; ", problems));

            string path = PathOf(def);
            string json = JsonUtility.ToJson(def, true);
            if (!File.Exists(path) || File.ReadAllText(path) != json)
            {
                File.WriteAllText(path, json);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        }

        static EnemySlotDef Patrol(string name, params RouteDef[] routes) => new EnemySlotDef { name = name, allowed = new[] { "Patrol" }, routes = routes };

        static EnemySlotDef Camera(string name, params MountDef[] mounts) => new EnemySlotDef { name = name, allowed = new[] { "Camera" }, mounts = mounts };

        // One of two that cover a corridor together, so they hang closer than chance would put them.
        static EnemySlotDef Lens(string name, MountDef mount) => new EnemySlotDef { name = name, allowed = new[] { "Camera" }, mounts = new[] { mount }, crowded = true };

        static RouteDef Route(params int[] xy)
        {
            var corners = new CellDef[xy.Length / 2];
            for (int i = 0; i < corners.Length; i++) corners[i] = new CellDef { x = xy[2 * i], y = xy[2 * i + 1] };
            return new RouteDef { corners = corners };
        }

        static MountDef Mount(float x, float y, float facing, float sweep = 0f) => new MountDef { x = x, y = y, facing = facing, sweep = sweep };
    }
}
