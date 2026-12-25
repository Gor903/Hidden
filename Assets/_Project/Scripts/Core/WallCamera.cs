namespace Hidden.Core
{
    // Never leaves its sweep: it only watches, and raises the alarm while its meter is full.
    public sealed class WallCamera
    {
        readonly GridMap map;
        readonly ICalmMotion motion;
        readonly ViewField view;
        readonly SuspicionConfig thresholds;
        readonly SuspicionMeter meter;
        readonly Smoke smoke;

        float time;

        public Pose Pose { get; private set; }
        public float Suspicion => meter.Value;
        public bool Alarmed => meter.Value >= thresholds.alertAt;

        public WallCamera(GridMap map, ICalmMotion motion, ViewField view, StealthConfig config, Smoke smoke = null)
        {
            this.map = map;
            this.motion = motion;
            this.view = view;
            this.smoke = smoke;
            thresholds = config.suspicion;
            meter = new SuspicionMeter(config.suspicion);
            Pose = motion.PoseAt(0f);
        }

        public void Tick(Vec2 player, float rangeMultiplier, float dt)
        {
            time += dt;
            Pose = motion.PoseAt(time);
            meter.Tick(Vision.Exposure(map, Pose, view, player, rangeMultiplier, smoke), dt);
        }

        // Switched off: it still swings, so its sweep is where it would have been when it comes back.
        public void TickBlind(float dt)
        {
            time += dt;
            Pose = motion.PoseAt(time);
            meter.Set(0f);
        }
    }
}
