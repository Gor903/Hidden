using System;

namespace Hidden.Core
{
    // Pads make the solver stricter than the game, so a solved route is safely unseen.
    [Serializable]
    public class SolverConfig
    {
        public float horizonSeconds = 60f;
        public int samplesPerCell = 4;
        public float rangePad = 0.25f;
        public float anglePadDegrees = 3f;
        public float contactPad = 0.25f;
    }
}
