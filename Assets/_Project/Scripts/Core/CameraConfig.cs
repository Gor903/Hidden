using System;

namespace Hidden.Core
{
    // A lens has a hard edge, so there is no periphery; sweep is the half-swing either side of the mount heading; alarm radius is how far officers hear it.
    [Serializable]
    public class CameraConfig
    {
        public float coneDegrees = 55f;
        public float range = 4.5f;
        public float sweepDegrees = 50f;
        public float periodMin = 6f;
        public float periodMax = 9f;
        public float alarmRadius = 8f;

        public ViewField View() => new ViewField(new ViewCone(coneDegrees / 2f, range));
    }
}
