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

        public Vec2 PlayerPosition { get; private set; }
        public Stance Stance { get; private set; }
        public bool InShadow { get; private set; }
        public bool Hidden { get; private set; }
        public Outcome Outcome { get; private set; }
        public float Elapsed { get; private set; }
        public IReadOnlyList<Officer> Officers => officers;
        public IReadOnlyList<WallCamera> Cameras => cameras;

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
