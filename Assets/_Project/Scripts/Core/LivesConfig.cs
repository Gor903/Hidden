using System;

namespace Hidden.Core
{
    [Serializable]
    public class LivesConfig
    {
        public int count = 3;
        public float shockStunSeconds = 1.2f;
        public float caughtPauseSeconds = 0.8f;
        public bool touchCostsLife = true;
    }
}
