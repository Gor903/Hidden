using Hidden.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Hidden.Tests.Release
{
    public class ReleaseSettingsTests
    {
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
    }
}
