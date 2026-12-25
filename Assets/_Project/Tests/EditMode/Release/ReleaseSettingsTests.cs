using System;
using System.Linq;
using Hidden.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hidden.Tests.Release
{
    public class ReleaseSettingsTests
    {
        static readonly NamedBuildTarget Android = NamedBuildTarget.Android;
        const string KeystoreName = "AndroidKeystoreName";
        const string KeyaliasName = "AndroidKeyaliasName";

        [Test]
        public void VerifyCommitted_HasNoProblems()
        {
            CollectionAssert.IsEmpty(ReleaseTool.VerifyCommitted());
        }

        // Swappy slowed frames to 6-15 fps on a Galaxy S24 Ultra under Samsung's 30 Hz game lock.
        [Test]
        public void FramePacing_IsOff()
        {
            Assert.IsFalse(PlayerSettings.Android.optimizedFramePacing);
        }

        [Test]
        public void VerifyCommitted_RejectsAKeystoreLeftInTheProject()
        {
            string old = RawGet(KeystoreName);
            ExpectProblem(() => RawSet(KeystoreName, "/tmp/leftover.keystore"), () => RawSet(KeystoreName, old), "keystore");
        }

        [Test]
        public void VerifyCommitted_RejectsAKeyAliasLeftInTheProject()
        {
            string old = RawGet(KeyaliasName);
            ExpectProblem(() => RawSet(KeyaliasName, "leftover"), () => RawSet(KeyaliasName, old), "key alias");
        }

        [Test]
        public void VerifyCommitted_RejectsCustomKeystoreSwitchedOn()
        {
            bool old = PlayerSettings.Android.useCustomKeystore;
            ExpectProblem(() => PlayerSettings.Android.useCustomKeystore = true,
                () => PlayerSettings.Android.useCustomKeystore = old, "useCustomKeystore");
        }

        [Test]
        public void VerifyCommitted_RejectsAPasswordLeftInTheProject()
        {
            string old = PlayerSettings.Android.keystorePass;
            ExpectProblem(() => PlayerSettings.Android.keystorePass = "leftover",
                () => PlayerSettings.Android.keystorePass = old, "password");
        }

        [Test]
        public void WipeSigning_ClearsEveryField()
        {
            string name = RawGet(KeystoreName);
            string alias = RawGet(KeyaliasName);
            bool custom = PlayerSettings.Android.useCustomKeystore;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                RawSet(KeystoreName, "/tmp/leftover.keystore");
                PlayerSettings.Android.keystorePass = "secret";
                RawSet(KeyaliasName, "leftover");
                PlayerSettings.Android.keyaliasPass = "secret";

                ReleaseTool.WipeSigning();

                Assert.IsFalse(PlayerSettings.Android.useCustomKeystore, "useCustomKeystore");
                Assert.IsEmpty(RawGet(KeystoreName), "keystoreName");
                Assert.IsEmpty(PlayerSettings.Android.keystorePass, "keystorePass");
                Assert.IsEmpty(RawGet(KeyaliasName), "keyaliasName");
                Assert.IsEmpty(PlayerSettings.Android.keyaliasPass, "keyaliasPass");
            }
            finally
            {
                RawSet(KeystoreName, name);
                RawSet(KeyaliasName, alias);
                PlayerSettings.Android.useCustomKeystore = custom;
            }
        }

        [Test]
        public void VerifyCommitted_ReadsBackManagedStripping()
        {
            ManagedStrippingLevel old = PlayerSettings.GetManagedStrippingLevel(Android);
            ExpectProblem(() => PlayerSettings.SetManagedStrippingLevel(Android, ManagedStrippingLevel.Low),
                () => PlayerSettings.SetManagedStrippingLevel(Android, old), "stripping");
        }

        [Test]
        public void VerifyCommitted_ReadsBackIl2CppConfiguration()
        {
            Il2CppCompilerConfiguration old = PlayerSettings.GetIl2CppCompilerConfiguration(Android);
            ExpectProblem(() => PlayerSettings.SetIl2CppCompilerConfiguration(Android, Il2CppCompilerConfiguration.Debug),
                () => PlayerSettings.SetIl2CppCompilerConfiguration(Android, old), "compiler configuration");
        }

        [Test]
        public void VerifyCommitted_ReadsBackGraphicsApis()
        {
            bool useDefault = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            GraphicsDeviceType[] old = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            ExpectProblem(() => PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 }),
                () =>
                {
                    PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, old);
                    PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, useDefault);
                }, "graphics APIs");
        }

        [Test]
        public void VerifyCommitted_ReadsBackDefaultGraphicsApisSwitchedOn()
        {
            bool useDefault = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            ExpectProblem(() => PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true),
                () => PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, useDefault), "graphics APIs");
        }

        [Test]
        public void VerifyCommitted_ReadsBackRenderOutsideSafeArea()
        {
            bool old = PlayerSettings.Android.renderOutsideSafeArea;
            ExpectProblem(() => PlayerSettings.Android.renderOutsideSafeArea = false,
                () => PlayerSettings.Android.renderOutsideSafeArea = old, "renderOutsideSafeArea");
        }

        [Test]
        public void VerifyCommitted_RejectsJavaMinification()
        {
            bool old = PlayerSettings.Android.minifyRelease;
            ExpectProblem(() => PlayerSettings.Android.minifyRelease = true,
                () => PlayerSettings.Android.minifyRelease = old, "minification");
        }

        [Test]
        public void VerifyCommitted_ReadsBackSdCardPermission()
        {
            bool old = PlayerSettings.Android.forceSDCardPermission;
            ExpectProblem(() => PlayerSettings.Android.forceSDCardPermission = true,
                () => PlayerSettings.Android.forceSDCardPermission = old, "forceSDCardPermission");
        }

        [Test]
        public void VerifyCommitted_ReadsBackUpsideDownAutorotation()
        {
            bool old = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            ExpectProblem(() => PlayerSettings.allowedAutorotateToPortraitUpsideDown = true,
                () => PlayerSettings.allowedAutorotateToPortraitUpsideDown = old, "upside-down");
        }

        [Test]
        public void HasEmptyIconLayer_FiresWhenAnyLayerIsNull()
        {
            var layer = new Texture2D(1, 1);
            try
            {
                Assert.IsTrue(ReleaseTool.HasEmptyIconLayer(new[] { new[] { layer, null } }), "background only");
                Assert.IsTrue(ReleaseTool.HasEmptyIconLayer(new[] { new[] { null, layer } }), "foreground only");
                Assert.IsTrue(ReleaseTool.HasEmptyIconLayer(new[] { new[] { layer, layer }, new[] { layer, null } }), "second icon");
                Assert.IsFalse(ReleaseTool.HasEmptyIconLayer(new[] { new[] { layer, layer } }), "both layers set");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(layer);
            }
        }

        // The PlayerSettings setter rewrites an empty keystore path, so these two go straight to the serialized asset.
        static SerializedObject ProjectSettings() =>
            new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);

        static string RawGet(string property) => ProjectSettings().FindProperty(property).stringValue;

        static void RawSet(string property, string value)
        {
            SerializedObject so = ProjectSettings();
            so.FindProperty(property).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A setting that drifts must show up as a problem, and putting it back must clear it.
        static void ExpectProblem(Action change, Action restore, string fragment)
        {
            try
            {
                change();
                string[] problems = ReleaseTool.VerifyCommitted().ToArray();
                Assert.IsTrue(problems.Any(p => p.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0),
                    $"no problem mentions '{fragment}'; got: {string.Join(" | ", problems)}");
            }
            finally
            {
                restore();
            }

            CollectionAssert.IsEmpty(ReleaseTool.VerifyCommitted(), "restoring the setting did not clear the problem");
        }
    }
}
