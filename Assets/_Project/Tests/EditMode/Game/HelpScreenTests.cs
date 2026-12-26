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
    public class HelpScreenTests
    {
        const int Wallet = 95;
        const int Nico = 1;
        const int MostTries = 400;
        const ulong Seed = 3;
        static readonly string[] Levels = { "level01", "level02", "level03" };

        HelpScreen screen;
        PlayerSave save;
        PrisonSim sim;
        int taken;
        int left;

        void Scene(float width, float height)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<HelpScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no help screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + Wallet }, TestEconomy.Def());
            sim = new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), Seed, new OfferMaker(save, Levels, Seed));
            taken = left = 0;
            screen.Taken += () => taken++;
            screen.Left += () => left++;
            screen.Bind(save);
        }

        // Asks again until the prisoner wants that very thing.
        Offer Ask(int room, string thing = null)
        {
            for (int i = 0; i < MostTries; i++)
            {
                Assert.IsTrue(sim.Letters.Ask(room, LetterKind.Help));
                Offer offer = sim.Letters.Offer(room);
                if (thing == null || offer.Thing == thing) return offer;
            }
            Assert.Fail("nobody asked for the " + thing);
            return null;
        }

        void Open(int room = Nico, string thing = null, float width = 1080f, float height = 2400f)
        {
            Scene(width, height);
            Offer offer = Ask(room, thing);
            screen.Open(room, offer, HomeHint.LevelNumber(Levels, offer.Level));
        }

        [Test]
        public void TheRequest_NamesTheThingTheLevelAndThePay()
        {
            Open();
            Offer offer = sim.Letters.Offer(Nico);
            string thing = ThingCatalogue.Name(offer.Thing);
            int level = HomeHint.LevelNumber(Levels, offer.Level);

            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual(Strings.Get(Strings.Key.CellOf, Roster.Name(Nico)), screen.TitleText);
            Assert.AreEqual(Roster.Name(Nico), screen.NameText);
            Assert.AreEqual(MoneyText.Of(Wallet), screen.BalanceText);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpAsk, thing, level), screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpFind, thing, level), screen.FindText);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpPays, Roster.Name(Nico)), screen.PaysText);
            Assert.AreEqual(MoneyText.Of(offer.Pay), screen.PayText);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpTake), screen.TakeText);
            Assert.AreEqual(Strings.Get(Strings.Key.HelpLater), screen.LaterText);
            StringAssert.Contains("thing_" + offer.Thing, screen.FindIconName);
        }

        [Test]
        public void EachButton_SaysWhatWasChosen()
        {
            Open();

            screen.TakeButton.onClick.Invoke();
            Assert.AreEqual((1, 0), (taken, left));

            screen.LaterButton.onClick.Invoke();
            Assert.AreEqual((1, 1), (taken, left));
        }

        [Test]
        public void NotNow_IsTheSameAsTheBackArrow()
        {
            Open();

            screen.BackButton.onClick.Invoke();
            Assert.AreEqual((0, 1), (taken, left));
            bool openAfterBack = screen.IsOpen;

            screen.LaterButton.onClick.Invoke();
            Assert.AreEqual((0, 2), (taken, left));
            Assert.AreEqual(openAfterBack, screen.IsOpen, "the screen only says it; home closes it");
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryText_FitsItsPlace(float width, float height)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                foreach (ThingDef thing in ThingCatalogue.All)
                {
                    Open(room, thing.Id, width, height);
                    TalkChecks.EveryTextFits(screen);
                }
            }
        }

        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open();
            TalkChecks.TooWideWordsGetSmaller(screen, "SpeechWords", "FindText", "PaysText", "TakeLabel", "LaterLabel");
        }
    }
}
