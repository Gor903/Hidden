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
        public const string Level01Path = "Assets/_Project/Levels/level01.json";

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

        public static TextAsset Write()
        {
            LevelDef def = Level01();
            var problems = def.Validate();
            if (problems.Count > 0) throw new InvalidOperationException("Level01 is broken: " + string.Join("; ", problems));

            Directory.CreateDirectory(Path.GetDirectoryName(Level01Path));
            string json = JsonUtility.ToJson(def, true);
            if (!File.Exists(Level01Path) || File.ReadAllText(Level01Path) != json)
            {
                File.WriteAllText(Level01Path, json);
                AssetDatabase.ImportAsset(Level01Path, ImportAssetOptions.ForceSynchronousImport);
            }
            return AssetDatabase.LoadAssetAtPath<TextAsset>(Level01Path);
        }

        static RouteDef Route(params int[] xy)
        {
            var corners = new CellDef[xy.Length / 2];
            for (int i = 0; i < corners.Length; i++) corners[i] = new CellDef { x = xy[2 * i], y = xy[2 * i + 1] };
            return new RouteDef { corners = corners };
        }

        static MountDef Mount(float x, float y, float facing) => new MountDef { x = x, y = y, facing = facing };
    }
}
