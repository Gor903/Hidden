using System;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEngine.Profiling;
#endif

namespace Hidden.Tests.Core
{
    // Counts managed allocations made by an action, proving first that the counter sees one.
    static class Allocations
    {
        static object sink;

        // Unity's GC has no per-thread byte counter, so the editor counts GC.Alloc profiler samples; the fast runner on plain .NET reads bytes. Zero means no allocation either way.
        public static long During(Action action)
        {
            long seen = Measure(() => sink = new object());
            GC.KeepAlive(sink);
            Assert.Greater(seen, 0L, "the counter does not see a single small object");
            return Measure(action);
        }

#if UNITY_EDITOR
        static long Measure(Action action)
        {
            Recorder recorder = Recorder.Get("GC.Alloc");
            // Disabling first flushes what the recorder itself allocated when it was created.
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            try
            {
                action();
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
            }
            return recorder.sampleBlockCount;
        }
#else
        static Func<long> bytes;

        static long Measure(Action action)
        {
            if (bytes == null)
            {
                var method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread");
                Assert.NotNull(method, "this runtime cannot count allocations");
                bytes = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
            }
            long before = bytes();
            action();
            return bytes() - before;
        }
#endif
    }
}
