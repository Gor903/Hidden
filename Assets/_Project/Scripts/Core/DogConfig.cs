using System;

namespace Hidden.Core
{
    // What a dog sees, for when one joins the enemies: less far than a person, but wider and quicker to notice.
    [Serializable]
    public class DogConfig
    {
        public float focusDegrees = 60f;
        public float focusRange = 2.5f;
        public float peripheralDegrees = 240f;
        public float peripheralRange = 2f;
        public float peripheralFill = 0.75f;

        public ViewField View() => new ViewField(new ViewCone(focusDegrees / 2f, focusRange), new ViewCone(peripheralDegrees / 2f, peripheralRange), peripheralFill);
    }
}
