using System;

namespace Hidden.Core
{
    // Multipliers on an enemy's view range; zero means unseen.
    [Serializable]
    public class VisibilityConfig
    {
        public float still = 1f;
        public float sneak = 0.8f;
        public float walk = 1f;
        public float run = 1f;
        public float shadowMoving = 0.5f;
        public float shadowStill = 0f;
    }
}
