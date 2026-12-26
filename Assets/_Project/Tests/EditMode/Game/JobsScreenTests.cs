using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class JobsScreenTests
    {
        const int MostCopies = 8;
        sealed class Days : IDaySource
        {
            public int? Today { get; set; }
        }

        JobsScreen screen;
        PlayerSave save;

        void Open(IDaySource days = null, float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<JobsScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no jobs screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:95" }, TestEconomy.Def(), days);
            screen.Bind(save, days ?? new UnknownDay());
            screen.Open();
        }

        [Test]
        public void AReadyJob_CanBeWorked_TheRestAreComingSoon()
        {
            Open();
            string asked = null;
            screen.WorkRequested += id => asked = id;
            foreach (JobDef job in JobCatalogue.All)
            {
                Assert.AreEqual(job.Ready, screen.WorkButton(job.Id).interactable, job.Id);
                Assert.AreEqual(job.Ready ? "Work" : "Coming soon", screen.WorkText(job.Id), job.Id);
                Assert.AreEqual(Strings.Get(job.NameKey), screen.NameText(job.Id));
            }

            foreach (string job in JobCatalogue.Ready)
            {
                screen.WorkButton(job).onClick.Invoke();
                Assert.AreEqual(job, asked);
            }
            Assert.AreEqual(JobCatalogue.All.Count, JobCatalogue.All.Count(j => screen.WorkButton(j.Id) != null));
        }

        [Test]
        public void ThePay_IsWhatTheNextJobPays()
        {
            Open();
            foreach (JobDef job in JobCatalogue.All) Assert.AreEqual(MoneyText.Of(save.JobPay(job.Id)), screen.PayText(job.Id), job.Id);
            string full = screen.PayText(JobCatalogue.Laundry);

            for (int i = 0; i < TestEconomy.Def().jobsAtFullPayPerDay; i++) save.FinishJob(JobCatalogue.Laundry);

            Assert.AreNotEqual(full, screen.PayText(JobCatalogue.Laundry), "the cut shows as soon as the pay is made");
            Assert.AreEqual(MoneyText.Of(save.JobPay(JobCatalogue.Laundry)), screen.PayText(JobCatalogue.Laundry));
            Assert.AreEqual(MoneyText.Of(save.Money), screen.BalanceText);
        }

        [Test]
        public void TheSubText_FollowsTheKnownDay()
        {
            int full = TestEconomy.Def().jobsAtFullPayPerDay;
            Open();
            Assert.AreEqual(Strings.Get(Strings.Key.JobsSub, full), screen.SubText);

            Open(new Days { Today = 5 });
            Assert.AreEqual(Strings.Get(Strings.Key.JobsSubDay, full), screen.SubText);
        }

        [Test]
        public void TheBackArrow_ClosesTheList()
        {
            Open();
            int closed = 0;
            screen.Closed += () => closed++;

            screen.BackButton.onClick.Invoke();

            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(1, closed);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryText_FitsItsPlace(float width, float height)
        {
            Open(null, width, height);
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                Rect box = text.rectTransform.rect;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredWidth, box.width + 1f, text.name + ": " + text.text);
            }
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void ComingSoon_IsOneLine_WithMarginsAtTheSides_AndStaysSoInAWiderFont(float width, float height)
        {
            Open(null, width, height);
            foreach (string words in new[] { "", " yes" })
            {
                Text label = screen.WorkLabel("dishes");
                label.text = Strings.Get(Strings.Key.ComingSoon) + words;
                screen.Relayout();
                Canvas.ForceUpdateCanvases();

                Rect box = label.rectTransform.rect;
                Rect button = ((RectTransform)label.transform.parent).rect;
                Assert.LessOrEqual(label.preferredWidth, box.width + 1f, "one line wide enough: " + label.text);
                Assert.LessOrEqual(label.preferredHeight, box.height + 1f, "one line: " + label.text);
                Assert.Less(box.width, button.width, "margins at both sides");
                Assert.AreEqual(button.width, box.width + 2f * JobsLayout.WorkMargin * new JobsLayout(width, height).Unit, 1f);
                Assert.IsFalse(label.resizeTextForBestFit, "it is sized to one line, not wrapped");
            }
            Assert.Less(screen.WorkLabel("dishes").fontSize, Mathf.RoundToInt(JobsLayout.WorkFont * new JobsLayout(width, height).Unit), "smaller than a short word");
        }

        // A longer text stands in for a phone's wider font.
        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open();
            foreach (string name in new[] { "Sub", "Info", "Name" })
            {
                Text text = screen.GetComponentsInChildren<Text>().First(t => t.name == name);
                Overflow(text);
                Assert.IsTrue(ShowsAll(text), name);
            }
        }

        // Adds whole copies of the words until they no longer fit their box.
        static void Overflow(Text text)
        {
            string one = text.text;
            for (int copies = 0; copies < MostCopies && text.preferredHeight <= text.rectTransform.rect.height; copies++) text.text += " " + one;
            Assert.Greater(text.preferredHeight, text.rectTransform.rect.height, text.name + ": the setup needs a text that does not fit");
        }

        static bool ShowsAll(Text text)
        {
            var drawn = new TextGenerator();
            drawn.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            return drawn.characterCountVisible == text.text.Length;
        }
    }
}
