using System;

namespace Hidden.Core
{
    // Stick fractions are of the full stick radius; speeds are cells per second.
    [Serializable]
    public class MoveConfig
    {
        public float deadZone = 0.12f;
        public float walkFrom = 0.32f;
        public float runFrom = 0.65f;
        public float sneakSpeed = 1.2f;
        public float walkSpeed = 2.2f;
        public float runSpeed = 3.6f;
        public float radius = 0.3f;
        public float maxTick = 0.05f;
    }
}
