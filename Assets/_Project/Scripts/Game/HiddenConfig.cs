using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The one tuning asset; defaults live in the field values of the two config classes.
    [CreateAssetMenu(menuName = "Hidden/Config", fileName = "Hidden")]
    public sealed class HiddenConfig : ScriptableObject
    {
        public StealthConfig stealth = new StealthConfig();
        public ViewConfig view = new ViewConfig();
        public PrisonConfig prison = new PrisonConfig();
    }
}
