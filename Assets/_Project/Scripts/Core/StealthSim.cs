using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // One attempt at a level, driven only by the stick and time so it can be replayed exactly.
    public sealed class StealthSim
    {
        readonly GridMap map;
        readonly StealthConfig config;
        readonly Officer[] officers;
        readonly WallCamera[] cameras;
        readonly List<Flight> flights = new List<Flight>();
        float bottleHearing;

        public Vec2 PlayerPosition { get; private set; }
        public Stance Stance { get; private set; }
        public bool InShadow { get; private set; }
        public bool Hidden { get; private set; }
        public Outcome Outcome { get; private set; }
        public float Elapsed { get; private set; }
        public IReadOnlyList<Officer> Officers => officers;
        public IReadOnlyList<WallCamera> Cameras => cameras;
        public IReadOnlyList<Flight> Flights => flights;

        public StealthSim(GeneratedLevel level, StealthConfig config)
        {
            this.config = config;
            map = level.Map;
            PlayerPosition = map.Start.Center;
            var officerList = new List<Officer>();
            var cameraList = new List<WallCamera>();
            foreach (EnemySpec enemy in level.Enemies)
            {
                if (enemy.Kind == EnemyKind.Patrol) officerList.Add(new Officer(map, enemy.Motion, enemy.View, config));
                else cameraList.Add(new WallCamera(map, enemy.Motion, enemy.View, config));
            }
            officers = officerList.ToArray();
            cameras = cameraList.ToArray();
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (Outcome != Outcome.Playing) return;

            float rangeMultiplier = MovePlayer(stick, dt);
            if (map.IsExit(Cell.Of(PlayerPosition)))
            {
                Outcome = Outcome.Won;
                return;
            }

            Elapsed += dt;
            // Before the officers, so a guard already turns on the tick he hears it.
            for (int i = 0; i < flights.Count; i++)
                if (flights[i].Tick(dt)) MakeNoise(flights[i].To, bottleHearing);
            for (int i = 0; i < officers.Length; i++) officers[i].Tick(PlayerPosition, rangeMultiplier, dt);
            for (int i = 0; i < cameras.Length; i++)
            {
                cameras[i].Tick(PlayerPosition, rangeMultiplier, dt);
                if (cameras[i].Alarmed) AlertOfficersNear(cameras[i].Pose.Position);
            }

            for (int i = 0; i < officers.Length; i++)
            {
                if (officers[i].Catches(PlayerPosition)) Outcome = Outcome.Caught;
                else if (officers[i].Fired && Outcome == Outcome.Playing) Outcome = Outcome.Shot;
            }
        }

        // Sends every guard within the radius to look, walls or not; anything loud can call it.
        public void MakeNoise(Vec2 at, float radius)
        {
            for (int i = 0; i < officers.Length; i++)
                if (Vec2.Distance(at, officers[i].Pose.Position) <= radius) officers[i].Hear(at);
        }

        // Where a bottle would break; the aim is a share of the full throw, and longer than 1 counts as 1.
        public Vec2 BottleLanding(Vec2 aim, BottleDef bottle)
        {
            float length = aim.Length;
            if (length > 1f) aim = aim * (1f / length);
            return Landing.Nearest(map, PlayerPosition + aim * bottle.throwCells);
        }

        public bool ThrowBottle(Vec2 aim, BottleDef bottle)
        {
            if (Outcome != Outcome.Playing) return false;
            Vec2 to = BottleLanding(aim, bottle);
            bottleHearing = bottle.hearCells;
            float seconds = Math.Max(bottle.minSeconds, Vec2.Distance(PlayerPosition, to) / bottle.cellsPerSecond);
            FreeFlight().Start(PlayerPosition, to, seconds);
            return true;
        }

        Flight FreeFlight()
        {
            for (int i = 0; i < flights.Count; i++)
                if (!flights[i].Flying) return flights[i];
            flights.Add(new Flight());
            return flights[flights.Count - 1];
        }

        // The nearest guard the electroshock reaches with a clear line, or -1.
        public int ShockTarget(ShockDef shock)
        {
            int nearest = -1;
            float reach = shock.rangeCells;
            if (Outcome != Outcome.Playing) return nearest;
            for (int i = 0; i < officers.Length; i++)
            {
                float distance = Vec2.Distance(PlayerPosition, officers[i].Pose.Position);
                if (officers[i].Stopped || distance > reach || nearest >= 0 && distance == reach) continue;
                if (!GridRay.HasLine(map, PlayerPosition, officers[i].Pose.Position)) continue;
                nearest = i;
                reach = distance;
            }
            return nearest;
        }

        // The guard it froze, or -1 when none was in reach.
        public int Shock(ShockDef shock)
        {
            int target = ShockTarget(shock);
            if (target >= 0) officers[target].Freeze(shock.seconds, PlayerPosition);
            return target;
        }

        // Returns how far enemies can see the player now, as a fraction of their range.
        float MovePlayer(Vec2 stick, float dt)
        {
            float push = stick.Length;
            Stance = MoveModel.StanceOf(push, config.move);
            if (Stance != Stance.Still)
            {
                float distance = MoveModel.SpeedOf(Stance, config.move) * dt;
                PlayerPosition = MoveModel.Slide(map, PlayerPosition, stick * (distance / push), config.move.radius);
            }
            InShadow = map.IsShadow(Cell.Of(PlayerPosition));
            float rangeMultiplier = MoveModel.RangeMultiplier(Stance, InShadow, config.visibility);
            Hidden = rangeMultiplier <= 0f;
            return rangeMultiplier;
        }

        void AlertOfficersNear(Vec2 camera)
        {
            for (int i = 0; i < officers.Length; i++)
                if (Vec2.Distance(camera, officers[i].Pose.Position) <= config.camera.alarmRadius)
                    officers[i].RaiseAlert(PlayerPosition);
        }
    }
}
