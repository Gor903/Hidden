using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Release
{
    public class ManifestCheckTests
    {
        const string Internet = "android.permission.INTERNET";

        static string Shipped()
        {
            return File.ReadAllText(ReleaseSettings.ManifestPath);
        }

        static List<string> Check(string xml)
        {
            return ManifestCheck.Check(xml, ReleaseSettings.Permissions, ReleaseSettings.RemovedPermissions, ReleaseSettings.ActivityClass);
        }

        [Test]
        public void ShippedManifest_Passes()
        {
            CollectionAssert.IsEmpty(Check(Shipped()));
        }

        // The game opens no socket, so the build must not carry INTERNET even if Unity adds it.
        [Test]
        public void InternetRemovalMissing_Fails()
        {
            string xml = Shipped().Replace("android.permission.INTERNET\" tools:node=\"remove\"", "android.permission.INTERNET\"");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("INTERNET")));
        }

        [Test]
        public void RequiresInternet_MatchesPermissionList()
        {
            Assert.AreEqual(ReleaseSettings.RequiresInternet, ReleaseSettings.Permissions.Contains(Internet));
            Assert.AreEqual(!ReleaseSettings.RequiresInternet, ReleaseSettings.RemovedPermissions.Contains(Internet));
        }

        [Test]
        public void RequiredRemovalMissing_Fails()
        {
            var problems = ManifestCheck.Check(Shipped(), ReleaseSettings.Permissions, new[] { "android.permission.READ_PHONE_STATE" }, ReleaseSettings.ActivityClass);
            Assert.IsTrue(problems.Any(p => p.Contains("READ_PHONE_STATE")));
        }

        [Test]
        public void ExtraPermission_Fails()
        {
            string xml = Shipped().Replace("<application", "<uses-permission android:name=\"android.permission.CAMERA\" />\n<application");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("CAMERA")));
        }

        [Test]
        public void NoLauncher_Fails()
        {
            string xml = Shipped().Replace("android.intent.category.LAUNCHER", "android.intent.category.DEFAULT");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("LAUNCHER")));
        }

        [Test]
        public void WrongActivity_Fails()
        {
            string xml = Shipped().Replace(ReleaseSettings.ActivityClass, "com.example.Other");
            Assert.IsTrue(Check(xml).Any(p => p.Contains(ReleaseSettings.ActivityClass)));
        }

        [Test]
        public void InvalidXml_ReturnsProblemNotThrow()
        {
            List<string> problems = null;
            Assert.DoesNotThrow(() => problems = Check("<manifest"));
            Assert.IsNotEmpty(problems);
        }
    }
}
