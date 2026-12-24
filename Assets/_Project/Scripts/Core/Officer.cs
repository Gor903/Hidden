using System;

namespace Hidden.Core
{
    // Follows its schedule while calm; any disturbance pauses that schedule until the officer is back on it.
    public sealed class Officer
    {
        readonly GridMap map;
        readonly ICalmMotion calm;
        readonly ViewField view;
        readonly OfficerConfig config;
        readonly SuspicionConfig thresholds;
        readonly SuspicionMeter meter;
        readonly GridWalker walker;

        float calmTime;
        Vec2 lastSeen;
        float unseenSeconds;
        float lookSeconds;
        float lookFrom;

        public Pose Pose { get; private set; }
        public OfficerState State { get; private set; }
        public float Suspicion => meter.Value;

        public Officer(GridMap map, ICalmMotion calm, ViewField view, StealthConfig config)
        {
            this.map = map;
            this.calm = calm;
            this.view = view;
            this.config = config.officer;
            thresholds = config.suspicion;
            meter = new SuspicionMeter(config.suspicion);
            walker = new GridWalker(map, config.officer);
            Pose = calm.PoseAt(0f);
        }

        public void Tick(Vec2 player, float rangeMultiplier, float dt)
        {
            Act(dt);

            bool contact = IsNear(player, config.contactDistance);
            float exposure = contact ? 1f : Vision.Exposure(map, Pose, view, player, rangeMultiplier);
            bool seen = exposure > 0f;
            if (contact) meter.Fill();
            else meter.Tick(exposure, dt);
            if (seen)
            {
                lastSeen = player;
                unseenSeconds = 0f;
            }
            else unseenSeconds += dt;

            React(seen);
        }

        public void RaiseAlert(Vec2 at)
        {
            lastSeen = at;
            BecomeAlert();
        }

        public bool Catches(Vec2 player) => State == OfficerState.Alert && IsNear(player, config.catchDistance);

        bool IsNear(Vec2 player, float distance) =>
            Vec2.Distance(Pose.Position, player) <= distance && GridRay.HasLine(map, Pose.Position, player);

        void Act(float dt)
        {
            switch (State)
            {
                case OfficerState.Calm:
                    calmTime += dt;
                    Pose = calm.PoseAt(calmTime);
                    break;
                case OfficerState.Suspicious:
                    Search(dt);
                    break;
                case OfficerState.Alert:
                    Pose = walker.Step(Pose, config.chaseSpeed, dt);
                    break;
                case OfficerState.Returning:
                    Return(dt);
                    break;
            }
        }

        void Search(float dt)
        {
            if (!walker.Arrived)
            {
                Pose = walker.Step(Pose, config.investigateSpeed, dt);
                lookFrom = Pose.Facing;
                return;
            }
            lookSeconds += dt;
            // One full swing per search, ending where it began.
            double swing = Math.Sin(2.0 * Math.PI * lookSeconds / config.searchSeconds);
            Pose = new Pose(Pose.Position, Angles.Wrap(lookFrom + config.lookAroundDegrees * (float)swing));
        }

        void Return(float dt)
        {
            if (!walker.Arrived)
            {
                Pose = walker.Step(Pose, config.patrolSpeed, dt);
                return;
            }
            Pose home = calm.PoseAt(calmTime);
            float facing = Angles.MoveTowards(Pose.Facing, home.Facing, config.turnSpeed * dt);
            Pose = new Pose(home.Position, facing);
            if (Angles.Delta(facing, home.Facing) != 0f) return;
            walker.Clear();
            State = OfficerState.Calm;
        }

        void React(bool seen)
        {
            if (State == OfficerState.Alert)
            {
                meter.Fill();
                if (seen) walker.GoTo(Pose.Position, lastSeen);
                else if (unseenSeconds >= config.loseSightSeconds)
                {
                    meter.Set(thresholds.suspiciousAt);
                    BecomeSuspicious();
                }
                return;
            }
            if (meter.Value >= thresholds.alertAt)
            {
                BecomeAlert();
                return;
            }
            if (State == OfficerState.Suspicious)
            {
                if (seen) BecomeSuspicious();
                else if (walker.Arrived && lookSeconds >= config.searchSeconds) BecomeReturning();
                return;
            }
            if (meter.Value >= thresholds.suspiciousAt) BecomeSuspicious();
        }

        // Also restarts a search already under way.
        void BecomeSuspicious()
        {
            State = OfficerState.Suspicious;
            walker.GoTo(Pose.Position, lastSeen);
            lookSeconds = 0f;
            lookFrom = Pose.Facing;
        }

        void BecomeAlert()
        {
            State = OfficerState.Alert;
            meter.Fill();
            unseenSeconds = 0f;
            walker.GoTo(Pose.Position, lastSeen);
        }

        void BecomeReturning()
        {
            State = OfficerState.Returning;
            walker.GoTo(Pose.Position, calm.PoseAt(calmTime).Position);
        }
    }
}
