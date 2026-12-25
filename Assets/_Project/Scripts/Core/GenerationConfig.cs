using System;

namespace Hidden.Core
{
    // Speed jitter is a fraction either way; the start must stay unseen for the first seconds of a level.
    [Serializable]
    public class GenerationConfig
    {
        public float speedJitter = 0.1f;
        public float cornerWaitMin = 0.4f;
        public float cornerWaitMax = 1f;
        public float enemySpacing = 3f;
        public float startDistance = 5f;
        public float unseenStartSeconds = 3f;
        public int maxAttempts = 50;
        public int envelopeStartSteps = 5;
    }
}
