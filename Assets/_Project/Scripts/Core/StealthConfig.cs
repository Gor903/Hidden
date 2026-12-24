using System;

namespace Hidden.Core
{
    // All tunables for the stealth rules; defaults live in the field values so tests and the asset share them.
    [Serializable]
    public class StealthConfig
    {
        public MoveConfig move = new MoveConfig();
        public VisibilityConfig visibility = new VisibilityConfig();
        public SuspicionConfig suspicion = new SuspicionConfig();
        public OfficerConfig officer = new OfficerConfig();
        public DogConfig dog = new DogConfig();
        public CameraConfig camera = new CameraConfig();
        public GenerationConfig generation = new GenerationConfig();
        public SolverConfig solver = new SolverConfig();
        public StickConfig stick = new StickConfig();
        public LivesConfig lives = new LivesConfig();
    }
}
