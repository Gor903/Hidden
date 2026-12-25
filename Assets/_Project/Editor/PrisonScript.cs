using Hidden.Core;

namespace Hidden.Editor
{
    // A scripted thumb for the prison: waits in the cell until the guard is far from the way, then walks the route; it reads the sim and never changes it.
    public sealed class PrisonScript
    {
        // Further than the guard can walk and still see while the player crosses.
        public const float SafeDistance = 11f;

        const float WalkPush = 0.5f;
        const float Arrived = 0.08f;

        readonly Vec2[] route;
        readonly Vec2 crossing;
        int next;
        bool left;

        public bool Done { get; private set; }

        PrisonScript(PrisonSim sim, Vec2[] route)
        {
            this.route = route;
            crossing = new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y);
        }

        // Ends in the corridor in front of his own cell.
        public static PrisonScript ToCorridor(PrisonSim sim) => new PrisonScript(sim, new[] { new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y) });

        // Ends in front of the prisoner of that room.
        public static PrisonScript ToPrisoner(PrisonSim sim, int room) => new PrisonScript(sim, new[] { sim.Map.Door(0), sim.Map.Spot(room) });

        // The stick for this tick; zero while waiting, and once the route is done or the walk was interrupted.
        public Vec2 Next(PrisonSim sim)
        {
            if (Done) return Vec2.Zero;
            if (sim.State != PrisonState.Walking)
            {
                Done = true;
                return Vec2.Zero;
            }
            if (!left && Vec2.Distance(sim.Guard.Pose.Position, crossing) < SafeDistance) return Vec2.Zero;
            left = true;
            Vec2 way = route[next] - sim.PlayerPosition;
            if (way.Length > Arrived) return way * (WalkPush / way.Length);
            if (++next < route.Length) return Next(sim);
            Done = true;
            return Vec2.Zero;
        }
    }
}
