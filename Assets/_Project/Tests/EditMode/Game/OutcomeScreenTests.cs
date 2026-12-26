using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class OutcomeScreenTests
    {
        const int Wallet = 150;
        const int Nico = 1;
        const int Tom = 2;
        const int Slick = 3;
        const int ThingPay = 40;
        const int Back = 55;
        const int Lost = 50;

        OutcomeScreen screen;
        PlayerSave save;
        ViewConfig view;
        int left;

        void Scene(float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<OutcomeScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no outcome screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            view = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + Wallet }, TestEconomy.Def());
            left = 0;
            screen.Left += () => left++;
            screen.Bind(save);
        }

        [Test]
        public void Paid_Lied_AndThanks_ShowTheirOwnWordsAndSign()
        {
            Scene();

            screen.ShowThanks(Nico, "radio", ThingPay);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpThanks, ThingCatalogue.Name("radio"), MoneyText.Of(ThingPay)), screen.SpeechText);
            Assert.AreEqual(Roster.Name(Nico), screen.NameText);
            Assert.AreEqual(MoneyText.Gain(ThingPay), screen.GainText);
            Assert.AreEqual(view.kit.money, screen.GainColor);
            Assert.IsTrue(screen.BillInHandShown);
            Assert.IsFalse(screen.NoteShown);
            Assert.AreEqual(view.shop.stageWall, screen.WallColor);

            screen.ShowEnd(new LoanEnd(Tom, true, Back));
            Assert.AreEqual(Strings.Get(Strings.Key.LoanPaid, MoneyText.Of(Back)), screen.SpeechText);
            Assert.AreEqual(Roster.Name(Tom), screen.NameText);
            Assert.AreEqual(MoneyText.Gain(Back), screen.GainText);
            Assert.AreEqual(view.kit.money, screen.GainColor);
            Assert.IsTrue(screen.BillInHandShown);
            Assert.IsFalse(screen.NoteShown);
            Assert.AreEqual(view.shop.stageWall, screen.WallColor);

            screen.ShowEnd(new LoanEnd(Slick, false, Lost));
            Assert.AreEqual(Strings.Get(Strings.Key.LoanLied), screen.SpeechText);
            Assert.AreEqual(Roster.Name(Slick), screen.NameText);
            Assert.AreEqual(MoneyText.Loss(Lost), screen.GainText);
            Assert.AreEqual(view.prison.loss, screen.GainColor);
            Assert.IsFalse(screen.BillInHandShown);
            Assert.IsTrue(screen.NoteShown);
            Assert.AreEqual(Strings.Get(Strings.Key.LoanLiedNote), screen.NoteText);
            Assert.AreEqual(view.prison.liarWall, screen.WallColor);
            Assert.AreEqual(Strings.Get(Strings.Key.CellOf, Roster.Name(Slick)), screen.TitleText);

            screen.ShowThanks(Nico, "book", ThingPay);
            Assert.IsFalse(screen.NoteShown, "the lie's note does not stay for the next one");
            Assert.AreEqual(view.shop.stageWall, screen.WallColor);
        }

        [Test]
        public void OkAndTheBackArrow_BothLeave()
        {
            Scene();
            screen.ShowThanks(Nico, "radio", ThingPay);

            screen.OkButton.onClick.Invoke();
            screen.BackButton.onClick.Invoke();

            Assert.AreEqual(2, left);
            Assert.AreEqual(Strings.Get(Strings.Key.Ok), screen.OkText);
        }

        [Test]
        public void ADoubleTapOnTheButtonBefore_DoesNotCloseItUnread()
        {
            Scene();
            for (int time = 0; time < 2; time++)
            {
                screen.ShowEnd(new LoanEnd(Slick, false, Lost));
                Assert.IsFalse(screen.OkButton.interactable);
                screen.Step(view.prison.outcomeOkSeconds / 2f);
                Assert.IsFalse(screen.OkButton.interactable);
                screen.Step(view.prison.outcomeOkSeconds);
                Assert.IsTrue(screen.OkButton.interactable);
            }
        }

        [TestCase(1080f, 2400f, 0)]
        [TestCase(1080f, 1920f, 0)]
        [TestCase(1080f, 2400f, 1)]
        [TestCase(1080f, 1920f, 1)]
        [TestCase(1080f, 2400f, 2)]
        [TestCase(1080f, 1920f, 2)]
        public void EveryText_FitsItsPlace(float width, float height, int state)
        {
            Scene(width, height);
            if (state == 0) screen.ShowThanks(Nico, "radio", ThingPay);
            else screen.ShowEnd(new LoanEnd(Slick, state == 1, state == 1 ? Back : Lost));
            TalkChecks.EveryTextFits(screen);
        }

        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Scene();
            screen.ShowEnd(new LoanEnd(Slick, false, Lost));
            TalkChecks.TooWideWordsGetSmaller(screen, "SpeechWords", "Note");
        }
    }
}
