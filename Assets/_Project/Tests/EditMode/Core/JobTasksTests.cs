using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class JobTasksTests
    {
        [Test]
        public void EveryReadyJob_HasAGame_ThatStartsUndone_FromTheShippedNumbers()
        {
            foreach (string job in JobCatalogue.Ready)
            {
                JobTask task = JobTasks.New(job, new PrisonConfig(), 5);
                Assert.Greater(task.Total, 0, job);
                Assert.IsFalse(task.Over, job);
                Assert.AreEqual(0, task.Count, job);
            }
        }

        [Test]
        public void ATick_NeverAllocates()
        {
            foreach (string job in JobCatalogue.Ready)
            {
                JobTask task = JobTasks.New(job, new PrisonConfig(), 5);
                Assert.AreEqual(0L, Allocations.During(() =>
                {
                    for (int i = 0; i < 100; i++) task.Tick(1f / 60f);
                }), job);
            }
        }
    }
}
