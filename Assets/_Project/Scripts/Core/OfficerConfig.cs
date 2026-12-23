using System;

namespace Hidden.Core
{
    // Cone angle is the full width; speeds are cells per second and turn speed degrees per second.
    [Serializable]
    public class OfficerConfig
    {
        public float coneDegrees = 50f;
        public float range = 5f;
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
    }
}
