using System;
using System.IO;
using Hidden.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hidden.Editor
{
    // Builds Game.unity from code so the scene is never hand-wired and the same run gives the same scene.
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Game.unity";

        const float CameraSize = 8f;
        const float CameraDepth = -10f;
        static readonly Color Background = new Color32(0x14, 0x16, 0x1F, 255);

        [MenuItem("Hidden/Build Game Scene")]
        public static void Create()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            // A 2D unlit scene needs no HDR, and LDR targets are cheaper on phones.
            camera.allowHDR = false;
            cameraObject.transform.position = new Vector3(0f, 0f, CameraDepth);

            var game = new GameObject("Game");
            game.AddComponent<GameController>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save " + ScenePath);
        }
    }
}
