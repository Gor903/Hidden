using System;

namespace Hidden.Core
{
    [Serializable]
    public class SuspicionConfig
    {
        public float fillSeconds = 0.8f;
        public float drainSeconds = 1.5f;
        public float suspiciousAt = 0.4f;
        public float alertAt = 1f;
    }
}
