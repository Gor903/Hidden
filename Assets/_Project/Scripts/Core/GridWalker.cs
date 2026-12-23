using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Turns and walks a pose along a grid path to an exact point, without allocating after construction.
    internal sealed class GridWalker
    {
        // Closer than this a heading is rounding noise, so the point counts as reached.
        const float ArriveDistance = 1e-3f;

        readonly GridMap map;
        readonly OfficerConfig config;
        readonly GridPath.Scratch scratch;
        readonly List<Cell> path;
        Vec2 target;
        int next;

        public bool Arrived => next >= path.Count;

        public GridWalker(GridMap map, OfficerConfig config)
        {
            this.map = map;
            this.config = config;
            scratch = new GridPath.Scratch(map);
            path = new List<Cell>(map.Width * map.Height);
        }

        // Forgets the path; needed whenever something else has moved the walker since.
        public void Clear()
        {
            path.Clear();
            next = 0;
        }

        // An unreachable target leaves the walker arrived where it stands.
        public void GoTo(Vec2 from, Vec2 to)
        {
            target = to;
            Cell goal = Cell.Of(to);
            if (path.Count > 0 && path[path.Count - 1] == goal)
            {
                next = Math.Min(next, path.Count - 1);
                return;
            }
            GridPath.Find(map, Cell.Of(from), goal, path, scratch);
            // The walker's own cell is skipped: going back to its centre first would look like a stumble.
            next = path.Count > 1 ? 1 : 0;
        }

        public Pose Step(Pose pose, float speed, float dt)
        {
            Vec2 position = pose.Position;
            float facing = pose.Facing;
            float turn = config.turnSpeed * dt;
            float walk = speed * dt;
            while (!Arrived)
            {
                Vec2 point = next == path.Count - 1 ? target : path[next].Center;
                Vec2 toPoint = point - position;
                float distance = toPoint.Length;
                if (distance > ArriveDistance)
                {
                    float heading = toPoint.AngleDegrees;
                    float before = Math.Abs(Angles.Delta(facing, heading));
                    facing = Angles.MoveTowards(facing, heading, turn);
                    turn = Math.Max(0f, turn - before);
                    if (Math.Abs(Angles.Delta(facing, heading)) > config.walkWithinDegrees) break;
                    if (distance > walk)
                    {
                        position += toPoint * (walk / distance);
                        break;
                    }
                    walk -= distance;
                }
                position = point;
                next++;
            }
            return new Pose(position, facing);
        }
    }
}
