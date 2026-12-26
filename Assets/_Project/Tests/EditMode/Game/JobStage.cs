using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // One job's screen from the real scene on a canvas of a chosen size, with a task made from the shipped numbers.
    static class JobStage
    {
        public const int Pay = 20;

        public static JobScreen Open(string job, float width = 1080f, float height = 2400f, ulong seed = 7)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            JobScreen screen = Object.FindObjectsByType<JobScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None).SingleOrDefault(s => s.Job == job);
            Assert.IsNotNull(screen, "the scene has no screen for " + job + "; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            screen.Bind();
            screen.Open(JobTasks.New(job, new PrisonConfig(), seed), Pay);
            return screen;
        }
    }
}
