using System;
using System.Collections.Generic;
using Hidden.Core;

namespace Hidden.Tests.Core
{
    // The fourth level with the shipped item numbers, and a runner who throws the bottle, waits and runs for the exit.
    static class FourProof
    {
        const float Dt = 0.05f;
        const float RunnerSeconds = 40f;
        const float ThrowFrom = 5.3f;

        public static readonly StealthConfig Config = new StealthConfig();

        public static EconomyDef Economy()
        {
            EconomyDef economy = TestEconomy.Def();
            economy.bottle = new BottleDef { throwCells = 12f, hearCells = 6f, cellsPerSecond = 12f, minSeconds = 0.35f };
            economy.jammer = new JammerDef { seconds = 8f };
            return economy;
        }

        public static LevelGenerator Generator() => new LevelGenerator(LaterLevels.Four(), Config, Economy());

        public static List<GeneratedLevel> Levels(int count)
        {
            LevelGenerator generator = Generator();
            var levels = new List<GeneratedLevel>();
            for (ulong seed = 0; seed < (ulong)count; seed++)
                if (generator.TryGenerate(seed, out GeneratedLevel level)) levels.Add(level);
            return levels;
        }

        // Creeps up, throws, waits out of sight, then runs without ever stopping; the jammer goes on as he starts to run.
        public static Outcome Race(GeneratedLevel level, List<Cell> way, Vec2 landing, float wait, bool jammer)
        {
            EconomyDef economy = Economy();
            var sim = new StealthSim(level, Config);
            float thrownAt = -1f;
            bool running = false;
            int next = 1;
            while (sim.Outcome == Outcome.Playing && sim.Elapsed < RunnerSeconds)
            {
                Vec2 stick = Vec2.Zero;
                float y = sim.PlayerPosition.Y;
                if (thrownAt < 0f)
                {
                    if (y < ThrowFrom) stick = new Vec2(0f, 0.25f);
                    else if (sim.ThrowBottle((landing - sim.PlayerPosition) * (1f / economy.bottle.throwCells), economy.bottle)) thrownAt = sim.Elapsed;
                }
                else if (sim.Elapsed < thrownAt + wait) stick = y > 4.3f ? new Vec2(0f, -0.25f) : Vec2.Zero;
                else
                {
                    if (!running && jammer) sim.Jam(economy.jammer);
                    if (!running)
                        while (way[next].Center.Y <= y) next++;
                    running = true;
                    while (next < way.Count - 1 && Vec2.Distance(sim.PlayerPosition, way[next].Center) < 0.3f) next++;
                    stick = way[next].Center - sim.PlayerPosition;
                    stick = stick * (1f / Math.Max(0.01f, stick.Length));
                }
                sim.Tick(stick, Dt);
            }
            return sim.Outcome;
        }

        public static List<Cell> Way(GridMap map)
        {
            var best = new List<Cell>();
            var path = new List<Cell>();
            foreach (Cell exit in map.Exits)
                if (GridPath.Find(map, map.Start, exit, path) && (best.Count == 0 || path.Count < best.Count)) best = new List<Cell>(path);
            return best;
        }
    }
}
