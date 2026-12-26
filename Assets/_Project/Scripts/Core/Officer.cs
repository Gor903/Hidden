using System;

namespace Hidden.Core
{
    // Follows its schedule while calm; a side glimpse makes it look, a look makes it draw, and any disturbance pauses the schedule until the officer is back on it.
    public sealed class Officer
    {
        readonly GridMap map;
        readonly ICalmMotion calm;
        readonly ViewField view;
        readonly OfficerConfig config;
        readonly SuspicionConfig thresholds;
        readonly SuspicionMeter meter;
        readonly GridWalker walker;
        readonly Smoke smoke;

        float calmTime;
        Vec2 lastSeen;
        float unseenSeconds;
        float lookSeconds;
        float lookFrom;
        bool facingSighting;
        bool onlyHeard;
        float aimedSeconds;
        float stoppedSeconds;
        float stoppedFor;

        public Pose Pose { get; private set; }
        public OfficerState State { get; private set; }
        public float Suspicion => meter.Value;
        // His "?" comes from a noise alone; he has seen nothing yet.
        public bool OnlyHeard => State == OfficerState.Suspicious && onlyHeard;
        public bool Aiming => aimedSeconds > 0f;
        public bool Fired => aimedSeconds >= config.aimSeconds;
        // Out of action: he neither sees, hears, shoots nor catches.
        public bool Stopped => State == OfficerState.Frozen || State == OfficerState.Held || State == OfficerState.Down;
        // The share of the stop still to come, from 1 down to 0; nobody counts down for one who stays down.
        public float StopLeft => Stopped && State != OfficerState.Down ? 1f - stoppedSeconds / stoppedFor : 0f;

        public Officer(GridMap map, ICalmMotion calm, ViewField view, StealthConfig config, Smoke smoke = null)
        {
            this.map = map;
            this.calm = calm;
            this.view = view;
            this.smoke = smoke;
            this.config = config.officer;
            thresholds = config.suspicion;
            meter = new SuspicionMeter(config.suspicion);
            walker = new GridWalker(map, config.officer);
            Pose = calm.PoseAt(0f);
        }

        public void Tick(Vec2 player, float rangeMultiplier, float dt)
        {
            if (State == OfficerState.Down) return;
            if (Stopped)
            {
                stoppedSeconds += dt;
                if (stoppedSeconds >= stoppedFor) Investigate();
                return;
            }
            Act(dt);

            bool contact = IsNear(player, config.contactDistance);
            bool focused = Vision.Sees(map, Pose, view.Focus, player, rangeMultiplier, smoke);
            float exposure = focused ? 1f : Vision.Exposure(map, Pose, view, player, rangeMultiplier, smoke);
            bool seen = contact || exposure > 0f;
            if (contact) meter.Fill();
            else if (focused) meter.Set(meter.Value + dt / config.reactionSeconds);
            else meter.Tick(exposure, dt, thresholds.suspiciousAt);
            if (seen)
            {
                lastSeen = player;
                unseenSeconds = 0f;
            }
            else unseenSeconds += dt;

            React(seen, focused);
            // Losing the player for one tick puts the gun down, so the next aim starts over.
            aimedSeconds = focused && State == OfficerState.Alert ? aimedSeconds + dt : 0f;
        }

        public void RaiseAlert(Vec2 at)
        {
            if (Stopped) return;
            lastSeen = at;
            BecomeAlert();
        }

        // A guard already after the player trusts his eyes and lets the noise be.
        public void Hear(Vec2 at)
        {
            if (Stopped || State == OfficerState.Alert) return;
            lastSeen = at;
            bool nothingSeen = State != OfficerState.Suspicious || onlyHeard;
            Investigate();
            onlyHeard = nothingSeen;
        }

        // When the time is up he searches the place it came from.
        public void Freeze(float seconds, Vec2 from) => Stop(OfficerState.Frozen, seconds, from);

        // Hands up at the point of a knife; he searches afterwards like after a freeze.
        public void Hold(float seconds, Vec2 from) => Stop(OfficerState.Held, seconds, from);

        // Down for good, at the given spot, which is his own unless he fell in an earlier life.
        public void PutDown(Pose at)
        {
            Stop(OfficerState.Down, 0f, at.Position);
            Pose = at;
        }

        // Neither zone reaches that way, whatever the distance.
        public bool HasBehind(Vec2 at) => Math.Abs(Angles.Delta(Pose.Facing, (at - Pose.Position).AngleDegrees)) > view.WidestHalfAngle;

        void Stop(OfficerState how, float seconds, Vec2 from)
        {
            if (State == OfficerState.Down) return;
            State = how;
            stoppedSeconds = 0f;
            stoppedFor = seconds;
            lastSeen = from;
            aimedSeconds = 0f;
            meter.Set(0f);
        }

        void Investigate()
        {
            meter.Set(Math.Max(meter.Value, thresholds.suspiciousAt));
            BecomeSuspicious();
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
                    if (Aiming) Face(config.aimTurnSpeed * dt);
                    else Pose = walker.Step(Pose, config.chaseSpeed, dt);
                    break;
                case OfficerState.Returning:
                    Return(dt);
                    break;
            }
        }

        // Turns on the spot toward the last seen point; true once it is dead ahead.
        bool Face(float maxStep)
        {
            Vec2 toSeen = lastSeen - Pose.Position;
            if (toSeen.Length <= config.contactDistance) return true;
            float heading = toSeen.AngleDegrees;
            Pose = new Pose(Pose.Position, Angles.MoveTowards(Pose.Facing, heading, maxStep));
            return Angles.Delta(Pose.Facing, heading) == 0f;
        }

        void Search(float dt)
        {
            // The path's first step can lead away from the sighting, so he looks at it before he walks.
            if (!facingSighting)
            {
                facingSighting = Face(config.turnSpeed * dt);
                lookFrom = Pose.Facing;
                return;
            }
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

        void React(bool seen, bool focused)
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
            // In the focus there is no "?" on the way to the alert, only after a look too short for it.
            if (!focused && meter.Value >= thresholds.suspiciousAt) BecomeSuspicious();
        }

        // Also restarts a search already under way.
        void BecomeSuspicious()
        {
            State = OfficerState.Suspicious;
            onlyHeard = false;
            facingSighting = false;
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
