using Hidden.Core;

namespace Hidden.Tests.Core
{
    // The levels after the first as designed, so the checks run on the maps players get.
    static class LaterLevels
    {
        public const ulong FallbackSeed = 7;

        public static LevelDef Two() => new LevelDef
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

        public static LevelDef Three() => new LevelDef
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

        // A straight corridor with a guard walking in it and two cameras that never look away from it.
        public static LevelDef Four() => new LevelDef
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
