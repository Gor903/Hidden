using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hidden.Tests.PlayMode
{
    // Isolated input state so a scene's input module cannot leak shared actions into later fixtures.
    public class SceneSmokeTests : InputTestFixture
    {
        const string GameScene = "Game";

        [UnityTest]
        public IEnumerator GameScene_Loads_WithACamera()
        {
            SceneManager.LoadScene(GameScene);
            yield return null;

            Assert.AreEqual(GameScene, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindAnyObjectByType<Camera>(), "Game scene has no camera.");
        }

        [UnityTest]
        public IEnumerator GameScene_SetsTargetFrameRate60_WithoutVSync()
        {
            int savedRate = Application.targetFrameRate;
            int savedVSync = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            try
            {
                SceneManager.LoadScene(GameScene);
                yield return null;
                yield return null;

                Assert.AreEqual(60, Application.targetFrameRate);
                Assert.AreEqual(0, QualitySettings.vSyncCount);
            }
            finally
            {
                Application.targetFrameRate = savedRate;
                QualitySettings.vSyncCount = savedVSync;
            }
        }
    }
}
