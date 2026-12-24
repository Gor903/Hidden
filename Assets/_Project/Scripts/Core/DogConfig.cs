using System;

namespace Hidden.Core
{
    // What a dog sees, for when one joins the enemies: less far than a person, but wider and quicker to notice.
    [Serializable]
    public class DogConfig
    {
        public float focusDegrees = 60f;
        public float range = 2.5f;
        public float peripheralDegrees = 240f;
        public float peripheralFill = 0.75f;

        public ViewField View() => new ViewField(new ViewCone(focusDegrees / 2f, range), new ViewCone(peripheralDegrees / 2f, range), peripheralFill);
    }
}
