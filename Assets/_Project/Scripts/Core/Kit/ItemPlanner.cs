using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Looks for an unseen way out that throws one bottle and switches the cameras off once, by trying when and from where.
    public sealed class ItemPlanner
    {
        // Every how many walking steps another moment is tried.
        const int JamEvery = 4;
        const int LastJam = 12;
        const int ThrowEvery = 3;
        const int LastThrow = 45;
        // Ticks of the guards' own rules between two of the solver's samples; about a frame each.
        const int TicksPerSample = 7;
        static readonly int[] ReplayTicks = { 10, 14, 28 };
        static readonly Vec2 Nowhere = new Vec2(-1000f, -1000f);

        readonly GridMap map;
        readonly StealthConfig config;
        readonly EconomyDef economy;
        readonly Cell[] lures;
        readonly RouteSolver before;
        readonly RouteSolver after;

        public ItemPlanner(GridMap map, StealthConfig config, EconomyDef economy, Cell[] lures)
        {
            this.map = map;
            this.config = config;
            this.economy = economy;
            this.lures = lures;
            before = new RouteSolver(map, config);
            after = new RouteSolver(map, config);
        }

        // How many moments and spots the last search tried.
        public int Tries { get; private set; }

        public bool TryPlan(IReadOnlyList<EnemySpec> enemies, bool jammer, out ItemPlan plan)
        {
            Tries = 0;
            plan = null;
            int jamSteps = jammer ? (int)Math.Floor(economy.jammer.seconds / before.StepSeconds) : 0;
            for (int jam = 0; jam <= (jammer ? LastJam : 0); jam += JamEvery)
            {
                before.Search(enemies, map.Start, 0, jam, jam + jamSteps);
                for (int step = ThrowEvery; step <= LastThrow; step += ThrowEvery)
                {
                    if (!Furthest(step, out Cell from)) break;
                    foreach (Cell lure in lures)
                    {
                        if (Vec2.Distance(from.Center, lure.Center) > economy.bottle.throwCells) continue;
                        Tries++;
                        SolveResult rest = after.Search(Lured(enemies, from, lure, step), from, step, jam, jam + jamSteps);
                        if (!rest.Solvable) continue;
                        List<Cell> route = before.RouteTo(from, 0, step);
                        for (int i = 1; i < rest.Route.Count; i++) route.Add(rest.Route[i]);
                        var actions = new List<PlanAction>();
                        if (jammer) actions.Add(new PlanAction(KitItem.Jammer, jam));
                        actions.Insert(jam <= step ? actions.Count : 0, new PlanAction(KitItem.Bottle, step, lure));
                        plan = new ItemPlan(new SolveResult(route, rest.Seconds, rest.VisibilityTests), actions);
                        return true;
                    }
                }
            }
            return false;
        }

        // Plays the plan in the real rules at the pace of a slow, a usual and a fast phone; nobody may see him.
        public bool Works(GeneratedLevel level)
        {
            foreach (int ticks in ReplayTicks)
                if (!Works(level, ticks)) return false;
            return true;
        }

        bool Works(GeneratedLevel level, int ticksPerStep)
        {
            var sim = new StealthSim(level, config);
            IReadOnlyList<Cell> route = level.Plan.Walk.Route;
            float push = (config.move.walkFrom + config.move.runFrom) / 2f;
            float dt = before.StepSeconds / ticksPerStep;
            int next = 0;
            for (int step = 0; step + 1 < route.Count; step++)
            {
                for (; next < level.Plan.Actions.Count && level.Plan.Actions[next].Step == step; next++)
                {
                    PlanAction action = level.Plan.Actions[next];
                    bool worked = action.Item == KitItem.Jammer
                        ? sim.Jam(economy.jammer)
                        : sim.ThrowBottle((action.Target.Center - sim.PlayerPosition) * (1f / economy.bottle.throwCells), economy.bottle);
                    if (!worked) return false;
                }
                Vec2 stick = (route[step + 1].Center - route[step].Center) * push;
                for (int tick = 0; tick < ticksPerStep; tick++)
                {
                    sim.Tick(stick, dt);
                    if (sim.Seen) return false;
                }
            }
            return sim.Outcome == Outcome.Won;
        }

        // The cell nearest to a lure that can be reached unseen by then; throwing from further back never helps.
        bool Furthest(int step, out Cell best)
        {
            best = default;
            float bestDistance = float.PositiveInfinity;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (!before.Reached(cell, step)) continue;
                    foreach (Cell lure in lures)
                    {
                        float distance = Vec2.Distance(cell.Center, lure.Center);
                        if (distance >= bestDistance) continue;
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }
            return !float.IsPositiveInfinity(bestDistance);
        }

        // The same enemies with every guard who hears the bottle walking there by his own rules, as long as he sees nobody.
        List<EnemySpec> Lured(IReadOnlyList<EnemySpec> enemies, Cell from, Cell lure, int step)
        {
            float distance = Vec2.Distance(from.Center, lure.Center);
            float lands = step * before.StepSeconds + Math.Max(economy.bottle.minSeconds, distance / economy.bottle.cellsPerSecond);
            float interval = before.StepSeconds / before.SamplesPerStep;
            float dt = interval / TicksPerSample;
            int samples = before.HorizonSteps * before.SamplesPerStep + 1;
            var lured = new List<EnemySpec>(enemies.Count);
            foreach (EnemySpec enemy in enemies)
            {
                if (enemy.Kind != EnemyKind.Patrol || Vec2.Distance(enemy.Motion.PoseAt(lands).Position, lure.Center) > economy.bottle.hearCells)
                {
                    lured.Add(enemy);
                    continue;
                }
                var officer = new Officer(map, enemy.Motion, enemy.View, config);
                var poses = new Pose[samples];
                poses[0] = officer.Pose;
                bool heard = false;
                for (int tick = 1; tick <= (samples - 1) * TicksPerSample; tick++)
                {
                    if (!heard && tick * dt >= lands)
                    {
                        heard = true;
                        officer.Hear(lure.Center);
                    }
                    officer.Tick(Nowhere, 0f, dt);
                    if (tick % TicksPerSample == 0) poses[tick / TicksPerSample] = officer.Pose;
                }
                lured.Add(new EnemySpec(enemy.Kind, new RecordedMotion(poses, interval), enemy.View));
            }
            return lured;
        }
    }
}
