using System.IO;
using Hidden.Game;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Creates the tuning asset once; later runs only rewrite it, so edits made in the inspector survive a rebuild.
    public static class ConfigBuilder
    {
        public const string ConfigPath = "Assets/_Project/Config/Hidden.asset";

        public static HiddenConfig LoadOrCreate()
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigPath);
            if (config != null)
            {
                // Marks the asset so a field added to the config is written out, with the inspector's edits kept.
                EditorUtility.SetDirty(config);
                return config;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            config = ScriptableObject.CreateInstance<HiddenConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }
    }
}
