using System.IO;
using Hidden.Game;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Creates the tuning asset once and then leaves it alone, so edits made in the inspector survive a rebuild.
    public static class ConfigBuilder
    {
        public const string ConfigPath = "Assets/_Project/Config/Hidden.asset";

        public static HiddenConfig LoadOrCreate()
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigPath);
            if (config != null) return config;

            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            config = ScriptableObject.CreateInstance<HiddenConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }
    }
}
