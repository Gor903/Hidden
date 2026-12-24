using System;

namespace Hidden.Core
{
    // Angles are full widths, both zones share one range, and peripheral fill is a fraction of the meter's own rate; speeds are cells per second and turn speeds degrees per second.
    [Serializable]
    public class OfficerConfig
    {
        public float focusDegrees = 60f;
        public float range = 3.5f;
        public float peripheralDegrees = 200f;
        public float peripheralFill = 0.5f;
        public float reactionSeconds = 0.25f;
        public float aimSeconds = 0.8f;
        public float aimTurnSpeed = 45f;
        public float patrolSpeed = 1.5f;
        public float investigateSpeed = 1.8f;
        public float chaseSpeed = 3f;
        public float turnSpeed = 180f;
        public float walkWithinDegrees = 45f;
        public float searchSeconds = 3f;
        public float loseSightSeconds = 3f;
        public float contactDistance = 0.6f;
        public float catchDistance = 0.7f;
        public float lookAroundDegrees = 60f;

        public ViewField View() => new ViewField(new ViewCone(focusDegrees / 2f, range), new ViewCone(peripheralDegrees / 2f, range), peripheralFill);
    }
}
