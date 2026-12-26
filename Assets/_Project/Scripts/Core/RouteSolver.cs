using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Breadth-first search over (cell, step) for a walk to an exit that no undisturbed enemy sees.
    public sealed class RouteSolver
    {
        const int Unreached = -1;

        // Waiting comes first, then the four neighbours.
        static readonly int[] Dx = { 0, 1, -1, 0, 0 };
        static readonly int[] Dy = { 0, 0, 0, 1, -1 };

        // An enemy between two samples: its middle pose, and half the turn it makes meanwhile, which widens every zone.
        readonly struct Sight
        {
            public readonly Pose Pose;
            public readonly float HalfTurn;

            public Sight(Pose pose, float halfTurn)
            {
                Pose = pose;
                HalfTurn = halfTurn;
            }
        }

        readonly GridMap map;
        readonly StealthConfig config;
        readonly int samplesPerStep;
        readonly int horizonSteps;
        readonly int cellCount;
        // cameFrom[step * cellCount + cell] is the cell occupied one step earlier.
        readonly int[] cameFrom;
        readonly List<Sight[]> sights = new List<Sight[]>();
        int[] frontier;
        int[] reached;
        int visibilityTests;
        // Cameras see nothing from the first of these steps up to the second.
        int blindFrom;
        int blindTo;

        // Time to walk one cell; the solver's clock tick.
        public float StepSeconds { get; }

        public RouteSolver(GridMap map, StealthConfig config)
        {
            this.map = map;
            this.config = config;
            StepSeconds = 1f / config.move.walkSpeed;
            samplesPerStep = config.solver.samplesPerCell;
            horizonSteps = (int)Math.Floor(config.solver.horizonSeconds * config.move.walkSpeed);
            cellCount = map.Width * map.Height;
            cameFrom = new int[(horizonSteps + 1) * cellCount];
            frontier = new int[cellCount];
            reached = new int[cellCount];
        }

        public SolveResult Solve(IReadOnlyList<EnemySpec> enemies)
        {
            visibilityTests = 0;
            return Search(enemies, map.Start, 0, 0, 0);
        }

        // From a cell at a step of the level's clock, with the cameras off between two steps; the route starts at that cell.
        internal SolveResult Search(IReadOnlyList<EnemySpec> enemies, Cell start, int firstStep, int camerasOffFrom, int camerasOffTo)
        {
            blindFrom = camerasOffFrom;
            blindTo = camerasOffTo;
            SampleEnemies(enemies, horizonSteps * samplesPerStep);
            for (int i = 0; i < cameFrom.Length; i++) cameFrom[i] = Unreached;

            int frontierCount = 1;
            frontier[0] = IndexOf(start);
            for (int step = firstStep; step < horizonSteps && frontierCount > 0; step++)
            {
                int row = (step + 1) * cellCount;
                int reachedCount = 0;
                for (int f = 0; f < frontierCount; f++)
                {
                    Cell from = CellAt(frontier[f]);
                    for (int i = 0; i < Dx.Length; i++)
                    {
                        var to = new Cell(from.X + Dx[i], from.Y + Dy[i]);
                        if (map.IsBlocked(to)) continue;
                        int index = IndexOf(to);
                        if (cameFrom[row + index] != Unreached || IsSeen(enemies, from, to, step)) continue;
                        cameFrom[row + index] = frontier[f];
                        if (map.IsExit(to)) return new SolveResult(RouteTo(index, firstStep, step + 1), (step + 1) * StepSeconds, visibilityTests);
                        reached[reachedCount++] = index;
                    }
                }
                int[] spent = frontier;
                frontier = reached;
                reached = spent;
                frontierCount = reachedCount;
            }
            return new SolveResult(null, 0f, visibilityTests);
        }

        internal int HorizonSteps => horizonSteps;

        internal int SamplesPerStep => samplesPerStep;

        // Whether the last search got to that cell at that step; the first step belongs to nobody.
        internal bool Reached(Cell at, int step) => cameFrom[step * cellCount + IndexOf(at)] != Unreached;

        internal List<Cell> RouteTo(Cell at, int firstStep, int step) => RouteTo(IndexOf(at), firstStep, step);

        // Whether standing still at a cell from time zero goes unnoticed for that long.
        public bool StaysUnseen(IReadOnlyList<EnemySpec> enemies, Cell at, float seconds)
        {
            blindFrom = blindTo = 0;
            int steps = (int)Math.Ceiling(seconds / StepSeconds);
            SampleEnemies(enemies, steps * samplesPerStep);
            for (int step = 0; step < steps; step++)
                if (IsSeen(enemies, at, at, step)) return false;
            return true;
        }

        void SampleEnemies(IReadOnlyList<EnemySpec> enemies, int count)
        {
            while (sights.Count < enemies.Count) sights.Add(Array.Empty<Sight>());
            float sampleSeconds = StepSeconds / samplesPerStep;
            for (int e = 0; e < enemies.Count; e++)
            {
                if (sights[e].Length < count) sights[e] = new Sight[count];
                Sight[] samples = sights[e];
                Pose before = enemies[e].Motion.PoseAt(0f);
                for (int i = 0; i < count; i++)
                {
                    Pose after = enemies[e].Motion.PoseAt((i + 1) * sampleSeconds);
                    float turn = Angles.Delta(before.Facing, after.Facing);
                    var middle = new Pose(Vec2.Lerp(before.Position, after.Position, 0.5f), Angles.Wrap(before.Facing + turn * 0.5f));
                    samples[i] = new Sight(middle, Math.Abs(turn) * 0.5f);
                    before = after;
                }
            }
        }

        bool IsSeen(IReadOnlyList<EnemySpec> enemies, Cell from, Cell to, int step)
        {
            // A step only counts as shaded when it never leaves shadow.
            bool shaded = map.IsShadow(from) && map.IsShadow(to);
            float multiplier = MoveModel.RangeMultiplier(from == to ? Stance.Still : Stance.Walk, shaded, config.visibility);
            float contact = config.officer.contactDistance + config.solver.contactPad;
            bool camerasOff = step >= blindFrom && step < blindTo;
            for (int s = 0; s < samplesPerStep; s++)
            {
                Vec2 player = Vec2.Lerp(from.Center, to.Center, (s + 0.5f) / samplesPerStep);
                for (int e = 0; e < enemies.Count; e++)
                {
                    if (camerasOff && enemies[e].Kind == EnemyKind.Camera) continue;
                    visibilityTests++;
                    Sight sight = sights[e][step * samplesPerStep + s];
                    if (enemies[e].Kind == EnemyKind.Patrol && Vec2.Distance(sight.Pose.Position, player) < contact) return true;
                    if (multiplier <= 0f) continue;
                    ViewField view = enemies[e].View;
                    if (IsInZone(sight, view.Focus, player, multiplier)) return true;
                    if (view.HasPeripheral && IsInZone(sight, view.Peripheral, player, multiplier)) return true;
                }
            }
            return false;
        }

        // The pad is added after the multiplier, so the scaled range goes into the cone itself.
        bool IsInZone(Sight sight, ViewCone zone, Vec2 player, float multiplier)
        {
            float halfAngle = zone.HalfAngle + config.solver.anglePadDegrees + sight.HalfTurn;
            return Vision.Sees(map, sight.Pose, new ViewCone(halfAngle, zone.Range * multiplier + config.solver.rangePad), player, 1f);
        }

        List<Cell> RouteTo(int index, int firstStep, int lastStep)
        {
            var route = new List<Cell>(lastStep - firstStep + 1);
            for (int step = lastStep; step > firstStep; step--)
            {
                route.Add(CellAt(index));
                index = cameFrom[step * cellCount + index];
            }
            route.Add(CellAt(index));
            route.Reverse();
            return route;
        }

        int IndexOf(Cell c) => c.Y * map.Width + c.X;

        Cell CellAt(int index) => new Cell(index % map.Width, index / map.Width);
    }
}
