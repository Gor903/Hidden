using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Fills a level's slots from a seed, rerolling until the fairness rules hold and the solver finds a way out.
    public sealed class LevelGenerator
    {
        readonly EnemySlotDef[] slots;
        readonly EnemyKind[][] allowedKinds;
        readonly StealthConfig config;
        readonly GridMap map;
        readonly RouteSolver solver;
        readonly Cell[] envelopeSpots;
        // Null for a level that can be won without items.
        readonly ItemPlanner planner;
        readonly bool jammer;

        public LevelGenerator(LevelDef def, StealthConfig config, EconomyDef economy = null)
        {
            List<string> problems = def.Validate();
            if (problems.Count > 0) throw new ArgumentException("Level '" + def.id + "' is broken: " + string.Join("; ", problems));
            this.config = config;
            map = GridMap.Parse(def.map);
            solver = new RouteSolver(map, config);
            envelopeSpots = EnvelopeSpots.In(map, config.generation.envelopeStartSteps);
            if (def.NeedsItems)
            {
                if (economy == null) throw new ArgumentNullException(nameof(economy), "Level '" + def.id + "' needs items, so its check needs their numbers.");
                planner = new ItemPlanner(map, config, economy, Array.ConvertAll(def.lures, lure => new Cell(lure.x, lure.y)));
                jammer = Array.Exists(def.needs, need => need.Item == KitItem.Jammer);
            }
            slots = def.slots ?? Array.Empty<EnemySlotDef>();
            allowedKinds = new EnemyKind[slots.Length][];
            for (int i = 0; i < slots.Length; i++)
                allowedKinds[i] = Array.ConvertAll(slots[i].allowed, name => (EnemyKind)Enum.Parse(typeof(EnemyKind), name));
        }

        // False when no attempt gave a fair, solvable level.
        public bool TryGenerate(ulong seed, out GeneratedLevel level)
        {
            var rng = new Rng(seed);
            for (int attempt = 1; attempt <= config.generation.maxAttempts; attempt++)
            {
                EnemySpec[] enemies = Roll(rng);
                if (!IsSpacedOut(enemies)) continue;
                if (!solver.StaysUnseen(enemies, map.Start, config.generation.unseenStartSeconds)) continue;
                SolveResult solution = solver.Solve(enemies);
                ItemPlan plan = null;
                if (planner != null)
                {
                    // Checked twice: nobody gets out without the items, and with them there is a way.
                    if (solution.Solvable || !planner.TryPlan(enemies, jammer, out plan)) continue;
                    solution = plan.Walk;
                }
                if (!solution.Solvable) continue;
                Cell? envelope = EnvelopeSpots.Pick(envelopeSpots, seed);
                level = new GeneratedLevel(seed, map, enemies, solution, attempt, envelope, EnvelopeSpots.PickThing(envelopeSpots, seed, envelope), plan);
                if (planner != null && !planner.Works(level)) continue;
                return true;
            }
            level = null;
            return false;
        }

        // The order of the draws is part of what a seed means: changing it changes every level.
        EnemySpec[] Roll(Rng rng)
        {
            var enemies = new EnemySpec[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                EnemyKind kind = allowedKinds[i][rng.Next(allowedKinds[i].Length)];
                enemies[i] = kind == EnemyKind.Patrol ? RollPatrol(slots[i], rng) : RollCamera(slots[i], rng);
            }
            return enemies;
        }

        EnemySpec RollPatrol(EnemySlotDef slot, Rng rng)
        {
            GenerationConfig g = config.generation;
            OfficerConfig officer = config.officer;
            CellDef[] corners = slot.routes[rng.Next(slot.routes.Length)].corners;
            int direction = rng.Next(2) == 0 ? 1 : -1;
            int first = rng.Next(corners.Length);
            float speed = officer.patrolSpeed * rng.Range(1f - g.speedJitter, 1f + g.speedJitter);
            float wait = rng.Range(g.cornerWaitMin, g.cornerWaitMax);
            float phase01 = rng.Range(0f, 1f);

            int n = corners.Length;
            var loop = new Vec2[n];
            for (int i = 0; i < n; i++)
            {
                CellDef c = corners[(first + direction * i + n) % n];
                loop[i] = new Cell(c.x, c.y).Center;
            }
            float period = new PatrolSchedule(loop, speed, wait, officer.turnSpeed, 0f).Period;
            var motion = new PatrolSchedule(loop, speed, wait, officer.turnSpeed, phase01 * period);
            return new EnemySpec(EnemyKind.Patrol, motion, officer.View());
        }

        EnemySpec RollCamera(EnemySlotDef slot, Rng rng)
        {
            CameraConfig camera = config.camera;
            MountDef mount = slot.mounts[rng.Next(slot.mounts.Length)];
            float period = rng.Range(camera.periodMin, camera.periodMax);
            float phase01 = rng.Range(0f, 1f);
            var motion = new CameraSweep(new Vec2(mount.x, mount.y), mount.facing, mount.sweep > 0f ? mount.sweep : camera.sweepDegrees, period, phase01);
            return new EnemySpec(EnemyKind.Camera, motion, camera.View());
        }

        bool IsSpacedOut(EnemySpec[] enemies)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                Vec2 at = enemies[i].Motion.PoseAt(0f).Position;
                if (enemies[i].Kind == EnemyKind.Patrol && Vec2.Distance(at, map.Start.Center) < config.generation.startDistance) return false;
                for (int j = 0; j < i; j++)
                    if (!slots[i].crowded && !slots[j].crowded && Vec2.Distance(at, enemies[j].Motion.PoseAt(0f).Position) < config.generation.enemySpacing) return false;
            }
            return true;
        }
    }
}
