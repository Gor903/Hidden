using System;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Command-line entry for tools/bootstrap.sh; the log marker is what the script trusts, since a batch editor can exit 0 after a failure.
    public static class ProjectBootstrap
    {
        public const string OkMarker = "[Hidden] CI step OK";

        public static void CISetup()
        {
            try
            {
                PlaceholderArt.Create();
                FigureArtBuilder.Create();
                ConfigBuilder.LoadOrCreate();
                LevelBuilder.Write();
                SceneBuilder.Create();
                ReleaseTool.Apply();
                AssetDatabase.SaveAssets();
                Debug.Log(OkMarker);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
