using System;
using System.Collections.Generic;
using Hidden.Core;

namespace Hidden.Tests.Core
{
    // Drives the player around the prison the way a careful thumb does: from doorway to doorway at walking speed, resting where it is safe.
    sealed class PrisonWalker
    {
        const float Dt = 0.05f;
        const float WalkPush = 0.5f;
        const float RestSeconds = 0.25f;
        const float Arrived = 0.08f;
        // Just inside the bars, further out than any prisoner's reach.
        const float HideFromCorridor = 1.1f;
        const float MostSeconds = 90f;

        readonly PrisonConfig config;
        readonly PrisonMap map;
        readonly StealthConfig stealth;
        readonly Pose[] guard;

        public PrisonWalker(PrisonConfig config, StealthConfig stealth)
        {
            this.config = config;
            this.stealth = stealth;
            map = new PrisonMap(config);
            var sim = new PrisonSim(config, stealth, 1);
            guard = new Pose[(int)(3f * MostSeconds / Dt)];
            for (int i = 0; i < guard.Length; i++)
            {
                guard[i] = sim.Guard.Pose;
                sim.Tick(Vec2.Zero, Dt);
            }
        }

        public Vec2 Hide(int room) => new Vec2(map.CorridorX + (room % 2 == 0 ? -HideFromCorridor : HideFromCorridor), map.Door(room).Y);

        // Rooms to pass through, with a rest in each; null when the time runs out. The start is a tick count on the guard's own clock.
        public List<(int Room, int LeaveAt)> Plan(int from, int to, int start, out int end)
        {
            int rest = (int)Math.Round(RestSeconds / Dt);
            var came = new Dictionary<(int, int), (int, int)>();
            var queue = new SortedSet<(int Time, int Room)> { (start, from) };
            var seen = new HashSet<(int, int)> { (start, from) };
            while (queue.Count > 0)
            {
                (int time, int room) = queue.Min;
                queue.Remove((time, room));
                if (room == to)
                {
                    end = time;
                    var steps = new List<(int, int)>();
                    for (var at = (time, room); came.TryGetValue(at, out var before); at = before)
                        if (before.Item2 != at.room) steps.Add((at.room, before.Item1));
                    steps.Reverse();
                    return steps;
                }
                if (time - start > MostSeconds / Dt) break;
                void Go(int nextTime, int next)
                {
                    if (!seen.Add((nextTime, next))) return;
                    came[(nextTime, next)] = (time, room);
                    queue.Add((nextTime, next));
                }
                Go(time + rest, room);
                for (int next = 0; next < PrisonMap.Rooms; next++)
                    if (next != room && Unseen(room, next, time, out int arrive)) Go(arrive, next);
            }
            end = -1;
            return null;
        }

        bool Unseen(int from, int to, int time, out int arrive)
        {
            arrive = time;
            Vec2 at = Hide(from);
            foreach (Vec2 corner in Way(from, to))
            {
                while (Vec2.Distance(at, corner) > Arrived)
                {
                    at = Step(at, corner);
                    arrive++;
                    if (map.RoomAt(at) != PrisonMap.Corridor && arrive < guard.Length) continue;
                    if (arrive >= guard.Length || Noticed(guard[arrive], map.ToSight(at))) return false;
                }
            }
            return true;
        }

        bool Noticed(Pose pose, Vec2 at) =>
            Vec2.Distance(pose.Position, at) <= stealth.officer.contactDistance || Vision.Exposure(map.Sight, pose, stealth.officer.View(), at, 1f) > 0f;

        public Vec2[] Way(int from, int to)
        {
            Vec2 a = Hide(from);
            Vec2 b = Hide(to);
            return new[] { new Vec2(map.CorridorX, a.Y), new Vec2(map.CorridorX, b.Y), b };
        }

        Vec2 Step(Vec2 at, Vec2 to) => MoveModel.Slide(map.Floor, at, Push(at, to) * (stealth.move.walkSpeed * Dt / WalkPush), stealth.move.radius);

        static Vec2 Push(Vec2 at, Vec2 to)
        {
            Vec2 way = to - at;
            return way * (WalkPush / way.Length);
        }

        public static bool WalkTo(PrisonSim sim, Vec2 to, ref int ticks)
        {
            while (Vec2.Distance(sim.PlayerPosition, to) > Arrived && sim.State == PrisonState.Walking && ticks < 100000)
            {
                sim.Tick(Push(sim.PlayerPosition, to), Dt);
                ticks++;
            }
            return sim.State == PrisonState.Walking;
        }
    }
}
