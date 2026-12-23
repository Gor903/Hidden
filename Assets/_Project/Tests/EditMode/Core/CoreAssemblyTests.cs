using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class CoreAssemblyTests
    {
        // Core must stay engine-free so rules, solver and generator run without Unity.
        [Test]
        public void Core_ReferencesNoUnityAssembly()
        {
            foreach (var reference in typeof(Rng).Assembly.GetReferencedAssemblies())
                StringAssert.DoesNotStartWith("Unity", reference.Name);
        }
    }
}
