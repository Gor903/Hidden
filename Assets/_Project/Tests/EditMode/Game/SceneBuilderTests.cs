using System.Linq;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class SceneBuilderTests
    {
        [SetUp]
        public void OpenGameScene() => EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);

        [Test]
        public void GameScene_EveryComponentIsFullyWired()
        {
            AssertWired<GameController>();
            AssertWired<LevelView>();
            AssertWired<ActorLayer>();
            AssertWired<StickInput>();
            AssertWired<StickView>();
            AssertWired<Hud>();
        }

        [Test]
        public void GameScene_ControllerUsesTheBuiltConfigAndLevel()
        {
            var controller = AssertWired<GameController>();
            var serialized = new SerializedObject(controller);

            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath), serialized.FindProperty("config").objectReferenceValue);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<TextAsset>(LevelBuilder.Level01Path), serialized.FindProperty("levelJson").objectReferenceValue);
            Assert.AreEqual(Camera.main, serialized.FindProperty("boardCamera").objectReferenceValue);
        }

        [Test]
        public void GameScene_HasAnOrthographicCameraInTheNightColour()
        {
            Camera camera = Camera.main;

            Assert.IsNotNull(camera, "no camera tagged MainCamera");
            Assert.IsTrue(camera.orthographic);
            Assert.AreEqual(new ViewConfig().background, camera.backgroundColor);
        }

        [Test]
        public void GameScene_HasAnOverlayCanvasAndAnInputSystemEventSystem()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);

            var events = Object.FindAnyObjectByType<EventSystem>();
            Assert.IsNotNull(events, "no EventSystem");
            Assert.IsNotNull(events.GetComponent<InputSystemUIInputModule>(), "UI input needs the Input System module");
            Assert.IsNull(events.GetComponent<StandaloneInputModule>(), "the old input module breaks with the Input System only");
        }

        [Test]
        public void GameScene_HudSitsInsideTheSafeArea_AndPanelsStartHidden()
        {
            var hud = AssertWired<Hud>();
            var fitter = Object.FindAnyObjectByType<SafeAreaFitter>();

            Assert.IsNotNull(fitter, "no SafeAreaFitter");
            Assert.IsTrue(hud.CaughtPanel.transform.IsChildOf(fitter.transform), "caught panel is outside the safe area");
            Assert.IsTrue(hud.EscapedPanel.transform.IsChildOf(fitter.transform), "escaped panel is outside the safe area");
            Assert.IsFalse(hud.CaughtPanel.activeSelf);
            Assert.IsFalse(hud.EscapedPanel.activeSelf);
        }

        [Test]
        public void GameScene_LivesSitInTheTopBarInsideTheSafeArea()
        {
            var hud = AssertWired<Hud>();
            var fitter = Object.FindAnyObjectByType<SafeAreaFitter>();
            RectTransform row = hud.HeartRow;

            Assert.IsNotNull(row, "no heart row");
            Assert.IsTrue(row.IsChildOf(fitter.transform), "the hearts are outside the safe area");
            Assert.AreEqual(1f - new ViewConfig().topBarFraction, row.anchorMin.y, 1e-4f, "the hearts leave the top bar");
            Assert.AreEqual(1f, row.anchorMax.y, 1e-4f);
            Assert.AreEqual(1f, row.anchorMax.x, 1e-4f, "the hearts sit at the right end");
            Assert.Less(row.offsetMax.x, 0f, "the hearts need the same inset as the level label");
        }

        [Test]
        public void GameScene_StickDrawingNeverBlocksTouches()
        {
            var stick = AssertWired<StickView>();
            foreach (Graphic graphic in stick.GetComponentsInChildren<Graphic>(true))
                Assert.IsFalse(graphic.raycastTarget, graphic.name + " would swallow a touch meant for the stick");
        }

        [Test]
        public void GameScene_ConeMaterialUsesTheMeshShader()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.ConeMaterialPath);

            Assert.IsNotNull(material);
            Assert.AreEqual("Universal Render Pipeline/2D/Mesh2D-Unlit-Default", material.shader.name);
        }

        [Test]
        public void BuildScenes_StillOnlyGame()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(ReleaseSettings.ScenePaths, scenes);
        }

        static T AssertWired<T>() where T : Object
        {
            var found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(found, "Game scene has no " + typeof(T).Name + ".");
            var serialized = new SerializedObject(found);
            for (SerializedProperty p = serialized.GetIterator(); p.NextVisible(true);)
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.name == "m_Script") continue;
                Assert.IsNotNull(p.objectReferenceValue, typeof(T).Name + "." + p.name + " is not wired.");
            }
            return found;
        }
    }
}
