using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hidden.Editor
{
    // Apply, Verify and Build, each reachable from the menu and the command line; Build refuses to run when Verify finds anything.
    public static class ReleaseTool
    {
        const string Tag = "[Hidden]";
        const string PlayerSettingsAsset = "ProjectSettings/ProjectSettings.asset";
        const string InputHandlerProperty = "activeInputHandler";
        const string CustomManifestProperty = "useCustomMainManifest";
        // activeInputHandler: 0 old manager, 1 Input System package, 2 both.
        const int InputHandlerPackage = 1;

        // ---- apply ------------------------------------------------------------

        [MenuItem("Hidden/Release/Apply Settings")]
        public static void Apply()
        {
            NamedBuildTarget target = NamedBuildTarget.Android;

            PlayerSettings.companyName = ReleaseSettings.CompanyName;
            PlayerSettings.productName = ReleaseSettings.ProductName;
            PlayerSettings.SetApplicationIdentifier(target, ReleaseSettings.ApplicationId);

            ApplyOrientation();

            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;

            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)ReleaseSettings.MinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)ReleaseSettings.TargetSdk;

            // ARM64 only: the store requires 64-bit and minSdk 26 makes 32-bit devices negligible.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);

            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Draw inside the cutout; the interface keeps itself clear with SafeAreaFitter.
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.Android.forceInternetPermission = ReleaseSettings.RequiresInternet;
            PlayerSettings.Android.forceSDCardPermission = false;

            // Swappy slowed frames to 6-15 fps on a Galaxy S24 Ultra under Samsung's 30 Hz game lock.
            PlayerSettings.Android.optimizedFramePacing = false;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;

            EditorBuildSettings.scenes = ReleaseSettings.ScenePaths
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();

            PlayerSettings.bundleVersion = ReleaseSettings.VersionName;
            // Only ever climbs: the store rejects a code it has already seen.
            if (PlayerSettings.Android.bundleVersionCode < 1)
                PlayerSettings.Android.bundleVersionCode = 1;

            ApplyIcons();

            // No public API for these two; the input handler only takes effect after an editor restart.
            EditProjectSetting(so =>
            {
                so.FindProperty(InputHandlerProperty).intValue = InputHandlerPackage;
                // A bool property ignores intValue without an exception.
                so.FindProperty(CustomManifestProperty).boolValue = true;
            });

            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Release settings applied.");
        }

        static void ApplyOrientation()
        {
            bool portrait = ReleaseSettings.Orientation == ReleaseOrientation.Portrait;
            bool landscape = ReleaseSettings.Orientation == ReleaseOrientation.Landscape;
            bool auto = ReleaseSettings.Orientation == ReleaseOrientation.Auto;

            PlayerSettings.defaultInterfaceOrientation = ExpectedOrientation();

            PlayerSettings.allowedAutorotateToPortrait = portrait || auto;
            // Upside-down stays off even in Auto: it puts the earpiece at the bottom.
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = landscape || auto;
            PlayerSettings.allowedAutorotateToLandscapeRight = landscape || auto;
        }

        static UIOrientation ExpectedOrientation()
        {
            return ReleaseSettings.Orientation == ReleaseOrientation.Auto ? UIOrientation.AutoRotation
                : ReleaseSettings.Orientation == ReleaseOrientation.Portrait ? UIOrientation.Portrait
                : UIOrientation.LandscapeLeft;
        }

        // Adaptive is the only non-obsolete Android icon kind in Unity 6; it takes two layers.
        static void ApplyIcons()
        {
            NamedBuildTarget target = NamedBuildTarget.Android;

            var flat = AssetDatabase.LoadAssetAtPath<Texture2D>(ReleaseSettings.IconPath);
            if (flat != null)
            {
                int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
                var icons = new Texture2D[sizes.Length];
                for (int i = 0; i < icons.Length; i++) icons[i] = flat;
                PlayerSettings.SetIcons(target, icons, IconKind.Application);
            }

            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ReleaseSettings.AdaptiveForegroundPath);
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(ReleaseSettings.AdaptiveBackgroundPath);
            if (foreground == null || background == null) return;

            PlatformIconKind kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(target, kind);

            foreach (PlatformIcon icon in adaptive)
                icon.SetTextures(background, foreground);

            PlayerSettings.SetPlatformIcons(target, kind, adaptive);
        }

        // ---- verify -----------------------------------------------------------

        // Everything stored in the committed project; a fresh CI checkout must pass it.
        public static List<string> VerifyCommitted()
        {
            var problems = new List<string>();
            NamedBuildTarget target = NamedBuildTarget.Android;

            string id = PlayerSettings.GetApplicationIdentifier(target);
            if (id != ReleaseSettings.ApplicationId)
                problems.Add($"Application id is '{id}', expected '{ReleaseSettings.ApplicationId}'.");

            if (PlayerSettings.productName != ReleaseSettings.ProductName)
                problems.Add($"Product name is '{PlayerSettings.productName}', expected '{ReleaseSettings.ProductName}'.");

            if (PlayerSettings.companyName != ReleaseSettings.CompanyName)
                problems.Add($"Company name is '{PlayerSettings.companyName}', expected '{ReleaseSettings.CompanyName}'.");

            if ((int)PlayerSettings.Android.minSdkVersion != ReleaseSettings.MinSdk)
                problems.Add($"minSdk is {(int)PlayerSettings.Android.minSdkVersion}, expected {ReleaseSettings.MinSdk}.");

            if ((int)PlayerSettings.Android.targetSdkVersion != ReleaseSettings.TargetSdk)
                problems.Add($"targetSdk is {(int)PlayerSettings.Android.targetSdkVersion}, expected {ReleaseSettings.TargetSdk}.");

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                problems.Add($"Target architectures are {PlayerSettings.Android.targetArchitectures}, expected ARM64 only.");

            if (PlayerSettings.GetScriptingBackend(target) != ScriptingImplementation.IL2CPP)
                problems.Add("Scripting backend is not IL2CPP.");

            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                problems.Add($"Color space is {PlayerSettings.colorSpace}, expected Linear.");

            problems.AddRange(VerifyOrientation());

            if (PlayerSettings.Android.applicationEntry != AndroidApplicationEntry.GameActivity)
                problems.Add($"Application entry is {PlayerSettings.Android.applicationEntry}, expected GameActivity " +
                             "(the custom manifest launches UnityPlayerGameActivity).");

            if (PlayerSettings.Android.forceInternetPermission != ReleaseSettings.RequiresInternet)
                problems.Add($"forceInternetPermission is {PlayerSettings.Android.forceInternetPermission}, " +
                             $"expected {ReleaseSettings.RequiresInternet}.");

            if (PlayerSettings.Android.optimizedFramePacing)
                problems.Add("Optimized frame pacing is on; it slowed frames to 6-15 fps on the test phone.");

            int handler = ReadProjectSetting(InputHandlerProperty);
            if (handler != InputHandlerPackage)
                problems.Add($"activeInputHandler is {handler}, expected {InputHandlerPackage} (Input System package only).");

            if (!ReadProjectFlag(CustomManifestProperty))
                problems.Add("useCustomMainManifest is off; Unity would ignore the custom manifest and restore the permissions it strips.");

            if (!File.Exists(ReleaseSettings.ManifestPath))
                problems.Add($"Custom manifest is missing at {ReleaseSettings.ManifestPath}; " +
                             "without it Unity adds the network permission back.");
            else
                problems.AddRange(ManifestCheck.Check(File.ReadAllText(ReleaseSettings.ManifestPath),
                    ReleaseSettings.Permissions, ReleaseSettings.RemovedPermissions, ReleaseSettings.ActivityClass));

            problems.AddRange(VerifyScenes());
            problems.AddRange(VerifyIcons(target));

            if (PlayerSettings.Android.bundleVersionCode <= 0)
                problems.Add("Bundle version code must be a positive integer.");

            if (PlayerSettings.bundleVersion != ReleaseSettings.VersionName)
                problems.Add($"Version name is '{PlayerSettings.bundleVersion}', expected '{ReleaseSettings.VersionName}'.");

            return problems;
        }

        // Machine-local editor settings; a fresh checkout has not run Apply, so only a local run can check these.
        public static List<string> VerifyLocal()
        {
            var problems = new List<string>();

            if (!EditorUserBuildSettings.buildAppBundle)
                problems.Add("Output format is APK; the store needs an app bundle.");

            if (EditorUserBuildSettings.development)
                problems.Add("Development build is on.");

            if (EditorUserBuildSettings.allowDebugging)
                problems.Add("Script debugging is on.");

            if (EditorUserBuildSettings.connectProfiler)
                problems.Add("Autoconnect profiler is on.");

            return problems;
        }

        public static List<string> Verify()
        {
            List<string> problems = VerifyCommitted();
            problems.AddRange(VerifyLocal());
            return problems;
        }

        static IEnumerable<string> VerifyOrientation()
        {
            bool portrait = ReleaseSettings.Orientation == ReleaseOrientation.Portrait;
            bool landscape = ReleaseSettings.Orientation == ReleaseOrientation.Landscape;
            UIOrientation expected = ExpectedOrientation();

            if (PlayerSettings.defaultInterfaceOrientation != expected)
                yield return $"Default orientation is {PlayerSettings.defaultInterfaceOrientation}, " +
                             $"expected {expected} for {ReleaseSettings.Orientation}.";

            // A locked game that still autorotates ships a layout nobody designed.
            if (portrait && (PlayerSettings.allowedAutorotateToLandscapeLeft ||
                             PlayerSettings.allowedAutorotateToLandscapeRight))
                yield return "Orientation is Portrait but landscape autorotation is still allowed.";

            if (landscape && PlayerSettings.allowedAutorotateToPortrait)
                yield return "Orientation is Landscape but portrait autorotation is still allowed.";
        }

        static IEnumerable<string> VerifyScenes()
        {
            string[] expected = ReleaseSettings.ScenePaths;
            string[] actual = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            // Order matters: the first enabled scene is the one that loads.
            if (!actual.SequenceEqual(expected))
                yield return $"Build list is [{string.Join(", ", actual)}], expected [{string.Join(", ", expected)}].";

            foreach (string path in expected)
            {
                if (!File.Exists(path))
                    yield return $"Scene missing at {path}.";
            }
        }

        static IEnumerable<string> VerifyIcons(NamedBuildTarget target)
        {
            PlatformIconKind kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(target, kind);

            if (adaptive == null || adaptive.Length == 0)
                yield return "No adaptive icon slots were returned; the Android module may be missing.";
            else if (adaptive.Any(i => i.GetTextures().All(t => t == null)))
                yield return "An adaptive icon layer is empty; the build would ship Unity's default icon.";

            foreach (string path in new[]
                     {
                         ReleaseSettings.IconPath,
                         ReleaseSettings.AdaptiveForegroundPath,
                         ReleaseSettings.AdaptiveBackgroundPath
                     })
            {
                if (!File.Exists(path))
                    yield return $"Icon source missing at {path}.";
                else if (new FileInfo(path).Length == 0)
                    yield return $"Icon at {path} is an empty file.";
            }
        }

        [MenuItem("Hidden/Release/Verify")]
        public static void VerifyMenu()
        {
            List<string> problems = Verify();
            if (problems.Count == 0)
            {
                Debug.Log($"{Tag} Verify passed: the project is releasable.");
                return;
            }

            Debug.LogError($"{Tag} Verify found {problems.Count} problem(s):\n  - " +
                           string.Join("\n  - ", problems));
        }

        // ---- project settings asset ---------------------------------------------

        static UnityEngine.Object LoadProjectSettings()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(PlayerSettingsAsset);
            if (assets == null || assets.Length == 0 || assets[0] == null)
                throw new InvalidOperationException($"Could not open {PlayerSettingsAsset}");
            return assets[0];
        }

        static int ReadProjectSetting(string property)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(PlayerSettingsAsset);
            if (assets == null || assets.Length == 0 || assets[0] == null) return -1;
            SerializedProperty found = new SerializedObject(assets[0]).FindProperty(property);
            return found == null ? -1 : found.intValue;
        }

        static bool ReadProjectFlag(string property)
        {
            SerializedProperty found = new SerializedObject(LoadProjectSettings()).FindProperty(property);
            return found != null && found.boolValue;
        }

        static void EditProjectSetting(Action<SerializedObject> edit)
        {
            var so = new SerializedObject(LoadProjectSettings());
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- build ------------------------------------------------------------

        [MenuItem("Hidden/Release/Build Bundle")]
        public static void BuildMenu() => Build();

        public static bool Build()
        {
            // Library-local setting: a fresh CI checkout has not run Apply.
            EditorUserBuildSettings.buildAppBundle = true;

            List<string> problems = Verify();
            if (problems.Count > 0)
            {
                Debug.LogError($"{Tag} BUILD REFUSED, {problems.Count} preflight problem(s):\n  - " +
                               string.Join("\n  - ", problems));
                return false;
            }

            Directory.CreateDirectory(ReleaseSettings.OutputDirectory);

            bool signed = ApplySigningFromEnvironment(out string signingNote);
            string fileName = signed
                ? ReleaseSettings.BundleName
                : Path.GetFileNameWithoutExtension(ReleaseSettings.BundleName) + "-UNSIGNED.aab";
            string output = Path.Combine(ReleaseSettings.OutputDirectory, fileName);

            Debug.Log($"{Tag} Building {output} ({signingNote})");

            var options = new BuildPlayerOptions
            {
                scenes = ReleaseSettings.ScenePaths,
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                // Passwords never linger in the project settings file.
                WipeSigningFromProjectSettings();
            }

            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok
                ? $"{Tag} Build succeeded: {output}"
                : $"{Tag} Build FAILED: {report.summary.result}, {report.summary.totalErrors} error(s)");

            // The size in a build report measures the intermediate project, not the artifact.
            if (ok && File.Exists(output))
                Debug.Log($"{Tag} Artifact on disk: {new FileInfo(output).Length} bytes");

            return ok;
        }

        // An unsigned build is still produced, but named so nobody mistakes it for a releasable one.
        static bool ApplySigningFromEnvironment(out string note)
        {
            string keystore = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeystore);
            string keystorePass = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeystorePass);
            string alias = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeyAlias);
            string aliasPass = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeyPass);

            if (string.IsNullOrEmpty(keystore) || string.IsNullOrEmpty(keystorePass) ||
                string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(aliasPass))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                note = $"unsigned, no {ReleaseSettings.EnvKeystore}* variables in the environment";
                return false;
            }

            if (!File.Exists(keystore))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                note = $"unsigned, keystore not found at {keystore}";
                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = aliasPass;

            note = $"signed with alias '{alias}'";
            return true;
        }

        static void WipeSigningFromProjectSettings()
        {
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
        }

        // ---- command line -------------------------------------------------------

        public static void CIVerify()
        {
            List<string> problems = Verify();
            foreach (string p in problems) Debug.LogError($"{Tag} PREFLIGHT: {p}");

            Debug.Log(problems.Count == 0
                ? $"{Tag} PREFLIGHT OK"
                : $"{Tag} PREFLIGHT FAILED with {problems.Count} problem(s)");

            EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        }

        public static void CIBuild()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // Every upload needs a higher code; bumped here, never by hand.
        public static void CIBumpVersionCode()
        {
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Version code is now {PlayerSettings.Android.bundleVersionCode}");
            EditorApplication.Exit(0);
        }
    }
}
