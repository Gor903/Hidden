using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Tests.Game
{
    // What holds for every job that is ready; a new job joins by being ready.
    public class JobScreenTests
    {
        const float Tick = 1f / 60f;
        const int Measured = 10;
        const int Windows = 6;
        const int MostCopies = 8;
        const float LongSeconds = 100f;

        static IEnumerable<string> Ready => JobCatalogue.Ready;

        [TestCaseSource(nameof(Ready))]
        public void PlayedThrough_ItFinishesOnce_AndShowsThePay(string job)
        {
            JobScreen screen = JobStage.Open(job);
            int finished = 0, left = 0;
            bool done = false;
            screen.Finished += () => finished++;
            screen.Left += d =>
            {
                left++;
                done = d;
            };
            Assert.IsTrue(screen.HintVisible);
            Assert.IsFalse(screen.OkButton.gameObject.activeInHierarchy);

            JobHands.PlayTo(screen, screen.Running.Total / 2);
            Assert.AreEqual(0, finished, "not before the last one");
            Assert.AreEqual((float)screen.Running.Count / screen.Running.Total, screen.BarShare, 1e-3f);
            Assert.Greater(screen.BarShare, 0f);
            JobHands.PlayAll(screen);

            Assert.AreEqual(1, finished);
            StringAssert.EndsWith("You earned " + JobStage.Pay, screen.CountText);
            Assert.IsFalse(screen.HintVisible);
            Assert.IsFalse(screen.IsHolding);
            Assert.AreEqual(Strings.Get(Strings.Key.Ok), screen.OkText);
            screen.Step(Tick);
            Assert.AreEqual(1, finished);

            screen.OkButton.onClick.Invoke();
            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(1, left);
            Assert.IsTrue(done);
        }

        [TestCaseSource(nameof(Ready))]
        public void Leaving_SaysItWasNotFinished(string job)
        {
            JobScreen screen = JobStage.Open(job);
            bool? done = null;
            screen.Left += d => done = d;
            JobHands.Play(screen);

            screen.BackButton.onClick.Invoke();

            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(false, done);
        }

        // The second visit starts from nothing, whatever the first one left.
        [TestCaseSource(nameof(Ready))]
        public void OpenedAgain_ItStartsOver(string job)
        {
            JobScreen screen = JobStage.Open(job);
            string start = screen.CountText;
            JobHands.PlayAll(screen);
            screen.Close();

            screen.Open(JobTasks.New(job, new PrisonConfig(), 8), JobStage.Pay);

            Assert.AreEqual(start, screen.CountText);
            Assert.AreEqual(0f, screen.BarShare);
            Assert.IsTrue(screen.HintVisible);
        }

        [TestCaseSource(nameof(Ready))]
        public void ANewScreenSize_KeepsWhatIsDone_AndCanBeFinished(string job)
        {
            JobScreen screen = JobStage.Open(job);
            JobHands.PlayTo(screen, 1);
            string count = screen.CountText;

            ((RectTransform)Object.FindAnyObjectByType<Canvas>().transform).sizeDelta = new Vector2(1080f, 1920f);
            Canvas.ForceUpdateCanvases();
            screen.Refit();

            Assert.AreEqual(count, screen.CountText);
            JobHands.PlayAll(screen);
            Assert.IsTrue(screen.Running.Done);
        }

        [TestCaseSource(nameof(Ready))]
        public void AFrame_DoesNotAllocate(string job)
        {
            JobScreen screen = JobStage.Open(job);
            Vector2 from = JobHands.Move(screen)[0];
            void Frames()
            {
                for (int i = 0; i < Measured; i++)
                {
                    screen.Drag(from + new Vector2(i, 0f));
                    screen.Step(Tick);
                }
            }
            screen.Grab(from);
            Frames();

            // The clock's text is made anew once a second, so only some windows may hold one; a frame that allocates shows in all.
            long least = long.MaxValue;
            for (int i = 0; i < Windows; i++) least = System.Math.Min(least, Allocations.During(Frames));

            Assert.AreEqual(0L, least);
        }

        static IEnumerable<object[]> LimitedOnScreens => Limited.SelectMany(job => new[] { new object[] { job, 1080f, 2400f }, new object[] { job, 1080f, 1920f } });

        static readonly string[] Limited = { JobCatalogue.Dishes, JobCatalogue.Garden };

        [TestCaseSource(nameof(LimitedOnScreens))]
        public void WhenTimeRunsOut_ItOffersAnotherTry_AndNothingIsFinished(string job, float width, float height)
        {
            JobScreen screen = JobStage.Open(job, width, height);
            int finished = 0, again = 0, left = 0;
            screen.Finished += () => finished++;
            screen.Again += () => again++;
            screen.Left += _ => left++;
            screen.Grab(JobHands.Move(screen)[0]);

            screen.Step(LongSeconds);

            Assert.IsTrue(screen.Running.TimeUp);
            Assert.IsFalse(screen.IsHolding);
            Assert.AreEqual(Strings.Get(Strings.Key.JobTimeUp), screen.CountText);
            Assert.AreEqual(Strings.Get(Strings.Key.TryAgain), screen.OkText);
            Assert.IsFalse(screen.HintVisible);
            Assert.IsFalse(screen.Grab(JobHands.Move(screen)[0]), "nothing can be played any more");
            AssertFits(screen);
            screen.OkButton.onClick.Invoke();
            Assert.AreEqual(1, again);
            Assert.AreEqual(0, finished + left);
            Assert.IsTrue(screen.IsOpen);

            screen.Open(JobTasks.New(job, new PrisonConfig(), 8), JobStage.Pay);
            Assert.IsTrue(screen.HintVisible);
            JobHands.PlayAll(screen);
            Assert.AreEqual(1, finished);
        }

        static IEnumerable<object[]> ReadyOnScreens => Ready.SelectMany(job => new[] { new object[] { job, 1080f, 2400f }, new object[] { job, 1080f, 1920f } });

        [TestCaseSource(nameof(ReadyOnScreens))]
        public void EveryText_FitsItsPlace_AtTheStartAndAtTheEnd(string job, float width, float height)
        {
            JobScreen screen = JobStage.Open(job, width, height);
            AssertFits(screen);
            JobHands.PlayAll(screen);
            AssertFits(screen);
        }

        static void AssertFits(JobScreen screen)
        {
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + 1f, text.name + ": " + text.text);
            }
        }

        // A longer text stands in for a phone's wider font.
        [TestCaseSource(nameof(Ready))]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere(string job)
        {
            JobScreen screen = JobStage.Open(job);
            foreach (string name in new[] { "Hint", "Sorted", "Title" })
            {
                Text text = screen.GetComponentsInChildren<Text>().First(t => t.name == name);
                string one = text.text;
                for (int copies = 0; copies < MostCopies && text.preferredHeight <= text.rectTransform.rect.height; copies++) text.text += " " + one;
                Assert.Greater(text.preferredHeight, text.rectTransform.rect.height, name + ": the setup needs a text that does not fit");
                Assert.IsTrue(ShowsAll(text), name);
            }
        }

        static bool ShowsAll(Text text)
        {
            var drawn = new TextGenerator();
            drawn.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            return drawn.characterCountVisible == text.text.Length;
        }
    }
}
