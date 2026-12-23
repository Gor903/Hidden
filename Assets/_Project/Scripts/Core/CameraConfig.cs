using System;

namespace Hidden.Core
{
    // Sweep is the half-swing either side of the mount heading; alarm radius is how far officers hear it.
    [Serializable]
    public class CameraConfig
    {
        public float coneDegrees = 40f;
        public float range = 6f;
        public float sweepDegrees = 50f;
        public float periodMin = 6f;
        public float periodMax = 9f;
        public float alarmRadius = 8f;
    }
}
