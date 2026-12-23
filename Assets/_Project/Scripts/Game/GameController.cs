using UnityEngine;

namespace Hidden.Game
{
    public sealed class GameController : MonoBehaviour
    {
        const int TargetFrameRate = 60;

        void Awake()
        {
            // VSync off so the explicit target governs pacing instead of the display's refresh rate.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
