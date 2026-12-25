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
    public class GiftScreenTests
    {
        const int MostCopies = 8;
        const int Wallet = 95;
        const int ThirdGift = 2;
        const float Later = 10f;
        const string ThirdComing = "|gift=day:1,next:2";
        const string SeventhComing = "|gift=day:1,next:6";

        sealed class Days : IDaySource
        {
            public int? Today { get; set; }
        }

        GiftScreen screen;
        PlayerSave save;
        Days days;
        int closed;

        void Open(int? today, string gift = ThirdComing, float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<GiftScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no gift screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            days = new Days { Today = today };
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + Wallet + gift }, TestEconomy.Def(), days);
            closed = 0;
            screen.Closed += () => closed++;
            screen.Bind(save);
            screen.Wear(Look.Default);
            screen.Open();
        }

        static int Amount(int gift) => TestEconomy.Def().dailyGift[gift];

        [Test]
        public void Taking_PaysOnce_ShowsTaken_AndTheButtonBecomesOk()
        {
            Open(2);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTitle), screen.HeadlineText);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTake), screen.TakeText);
            Assert.IsTrue(screen.TakeButton.interactable);
            Assert.IsTrue(screen.EnvelopeShown);

            screen.TakeButton.onClick.Invoke();

            Assert.AreEqual(Wallet + Amount(ThirdGift), save.Money);
            Assert.AreEqual(MoneyText.Of(save.Money), screen.BalanceText);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTomorrow), screen.HeadlineText);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTaken), screen.WorthText(ThirdGift));
            Assert.AreEqual(Strings.Get(Strings.Key.Ok), screen.TakeText);
            Assert.IsFalse(screen.EnvelopeShown, "the envelope is empty once taken");
            Assert.IsFalse(screen.TakeButton.interactable, "not before the moment has passed");

            screen.Step(Later);

            Assert.IsTrue(screen.TakeButton.interactable);
        }

        [Test]
        public void ADoubleTap_NeitherPaysTwice_NorCloses()
        {
            Open(2);

            screen.TakeButton.onClick.Invoke();
            screen.TakeButton.onClick.Invoke();

            Assert.AreEqual(Wallet + Amount(ThirdGift), save.Money);
            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual(0, closed);
        }

        [Test]
        public void Ok_ClosesAfterAMoment()
        {
            Open(2);
            screen.TakeButton.onClick.Invoke();
            screen.Step(Later);

            screen.TakeButton.onClick.Invoke();

            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void WithNoDay_TakeIsGrey_AndTheBoxAsksForInternet()
        {
            Open(null);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTitle), screen.HeadlineText);
            Assert.IsFalse(screen.TakeButton.interactable);
            Assert.IsTrue(screen.ConnectShown);
            Assert.IsTrue(screen.EnvelopeShown);

            screen.TakeButton.onClick.Invoke();

            Assert.AreEqual(Wallet, save.Money, "nothing is paid without a day");
            Assert.IsTrue(screen.IsOpen);
        }

        [Test]
        public void TheDayBecomingKnown_TurnsTheButtonOn()
        {
            Open(null);

            days.Today = 2;
            screen.Follow();

            Assert.IsTrue(screen.TakeButton.interactable);
            Assert.IsFalse(screen.ConnectShown);
        }

        [Test]
        public void ANewDayWhileOpen_OffersTheNextGift()
        {
            Open(2);
            screen.TakeButton.onClick.Invoke();

            days.Today = 3;
            screen.Step(0f);

            Assert.AreEqual(Strings.Get(Strings.Key.GiftTitle), screen.HeadlineText);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTake), screen.TakeText);
            Assert.AreEqual(Strings.Get(Strings.Key.GiftTaken), screen.WorthText(ThirdGift));
            Assert.AreEqual(MoneyText.Of(Amount(ThirdGift + 1)), screen.WorthText(ThirdGift + 1));
            Assert.IsTrue(screen.EnvelopeShown);
            Assert.IsTrue(screen.TakeButton.interactable);
        }

        [Test]
        public void TheSeventhCard_ShowsTheBigAmount()
        {
            Open(2, SeventhComing);
            Assert.AreEqual(MoneyText.Of(Amount(GiftRecord.Round - 1)), screen.WorthText(GiftRecord.Round - 1));
            Assert.Greater(Amount(GiftRecord.Round - 1), Amount(0));

            screen.TakeButton.onClick.Invoke();

            Assert.AreEqual(Wallet + Amount(GiftRecord.Round - 1), save.Money);
        }

        [Test]
        public void AfterTheSeventh_ANewRoundStarts()
        {
            Open(2, SeventhComing);
            screen.TakeButton.onClick.Invoke();

            days.Today = 3;
            screen.Step(0f);

            for (int i = 0; i < GiftRecord.Round; i++)
                Assert.AreEqual(MoneyText.Of(Amount(i)), screen.WorthText(i), "card " + i + " is open again");
            Assert.AreEqual(Strings.Get(Strings.Key.GiftNumber, 1), screen.NameText(0));
        }

        [TestCase(1080f, 2400f, 0)]
        [TestCase(1080f, 2400f, 1)]
        [TestCase(1080f, 2400f, 2)]
        [TestCase(1080f, 1920f, 0)]
        [TestCase(1080f, 1920f, 1)]
        [TestCase(1080f, 1920f, 2)]
        public void EveryText_FitsItsPlace(float width, float height, int state)
        {
            Open(state == 1 ? (int?)null : 2, ThirdComing, width, height);
            if (state == 2) screen.TakeButton.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                Rect box = text.rectTransform.rect;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredWidth, box.width + 1f, text.name + ": " + text.text);
            }
        }

        // A longer text stands in for a phone's wider font.
        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open(null);
            foreach (string name in new[] { "Headline", "Sub", "Note", "ConnectText", "Name", "Worth" })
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
