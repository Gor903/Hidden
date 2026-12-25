using Hidden.Core;

namespace Hidden.Tests.Core
{
    // The first level as designed, so the solver is measured on the map players get.
    static class LevelOne
    {
        public const ulong FallbackSeed = 7;

        public static LevelDef Def() => new LevelDef
        {
            id = "level01",
            fallbackSeed = FallbackSeed,
            fastSeconds = 30f,
            map = new[]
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
            },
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

        static RouteDef Route(params int[] xy)
        {
            var corners = new CellDef[xy.Length / 2];
            for (int i = 0; i < corners.Length; i++) corners[i] = new CellDef { x = xy[2 * i], y = xy[2 * i + 1] };
            return new RouteDef { corners = corners };
        }

        static MountDef Mount(float x, float y, float facing) => new MountDef { x = x, y = y, facing = facing };
    }
}
