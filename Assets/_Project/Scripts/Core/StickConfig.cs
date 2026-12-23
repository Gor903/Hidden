using System;

namespace Hidden.Core
{
    // Radius is a fraction of screen width; the thumb zone is the lower fraction of the screen.
    [Serializable]
    public class StickConfig
    {
        public float radiusScreenWidth = 0.18f;
        public float thumbZoneFraction = 0.5f;
    }
}
