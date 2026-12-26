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
    // The test economy lends 10, 30 or 60, for three finishes.
    public class LoanScreenTests
    {
        const int Nico = 1;
        const int Tom = 2;
        const int Slick = 3;
        const int Small = 10;
        const int Middle = 30;
        const int Large = 60;
        const int Rich = 500;
        const ulong Seed = 3;
        static readonly string[] Levels = { "level01" };

        LoanScreen screen;
        PlayerSave save;
        ViewConfig view;
        PrisonSim sim;
        int lent;
        int refused;
        int left;

        void Open(int room, int money, bool pays = true, float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<LoanScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no loan screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            view = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + money }, TestEconomy.Def());
            // The offer was raised while the wallet was full, and the screen opens on whatever the wallet holds now.
            var asker = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + Rich }, TestEconomy.Def());
            sim = new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), Seed, new OfferMaker(asker, Levels, Seed));
            Assert.IsTrue(sim.Letters.Ask(room, LetterKind.Loan, pays), "no offer");
            lent = refused = left = 0;
            screen.Lent += amount => lent = amount;
            screen.Refused += () => refused++;
            screen.Left += () => left++;
            screen.Bind(save);
            screen.Open(room, sim.Letters.Offer(room));
        }

        string Asks(int room, int amount) =>
            Strings.Get(Strings.Key.LoanAsk, MoneyText.Of(amount), save.Economy.loan.finishes, MoneyText.Of(save.BackFor(room, amount)));

        [TestCase(95, Middle)]
        [TestCase(Middle, Middle)]
        [TestCase(Middle - 1, Small)]
        [TestCase(Small, Small)]
        public void TheMiddleAmount_IsChosenFirst(int money, int chosen)
        {
            Open(Slick, money);

            Assert.AreEqual(chosen, screen.SelectedAmount);
            Assert.AreEqual(Asks(Slick, chosen), screen.SpeechText);
            Assert.IsTrue(screen.LendButton.interactable);
        }

        [Test]
        public void AnotherAmount_ChangesTheWordsAndTheButton()
        {
            Open(Slick, 95);
            string before = screen.SpeechText;

            screen.CardButton(2).onClick.Invoke();

            Assert.AreEqual(Large, screen.SelectedAmount);
            Assert.AreEqual(Asks(Slick, Large), screen.SpeechText);
            Assert.AreNotEqual(before, screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.LoanLend) + " " + Strings.Get(Strings.Key.LoanGetBack, MoneyText.Of(Large)) + " " + MoneyText.Of(save.BackFor(Slick, Large)), screen.LendText);

            screen.LendButton.onClick.Invoke();
            Assert.AreEqual(Large, lent);
            Assert.AreEqual(95, save.Money, "the screen only says it; home moves the money");

            screen.CardButton(2).onClick.Invoke();
            Assert.AreEqual(Large, screen.SelectedAmount, "the chosen card does nothing");
        }

        [Test]
        public void WhatHeCannotAfford_IsGreyAndDead()
        {
            Open(Slick, 35);
            Assert.AreEqual(Middle, screen.SelectedAmount);

            Assert.IsFalse(screen.CardButton(2).interactable);
            Assert.IsTrue(screen.CardButton(0).interactable);
            Color grey = view.shop.muted;
            grey.a = view.kit.unlitAlpha;
            Assert.AreEqual(grey, screen.CardColor(2));
            Assert.AreEqual(view.kit.money, screen.CardColor(1));

            screen.CardButton(2).onClick.Invoke();
            Assert.AreEqual(Middle, screen.SelectedAmount);
        }

        [Test]
        public void WithTooLittleMoney_LendingIsOff_AndSaysHowMuchIsNeeded()
        {
            Open(Slick, Small - 5);

            Assert.IsFalse(screen.LendButton.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.LoanShort, MoneyText.Of(Small)), screen.LendText);
            for (int i = 0; i < LoanDef.Cards; i++) Assert.IsFalse(screen.CardButton(i).interactable, "card " + i);

            screen.LendButton.onClick.Invoke();
            Assert.AreEqual(0, lent);
            screen.RefuseButton.onClick.Invoke();
            Assert.AreEqual(1, refused);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheDots_FollowTheClues(bool pays)
        {
            Open(Nico, 95, pays);
            Offer offer = sim.Letters.Offer(Nico);

            Assert.AreEqual(Strings.Get(Strings.Key.LoanNoticed), screen.NoticedText);
            for (int i = 0; i < Offer.ClueCount; i++)
            {
                Assert.AreEqual(offer.Clues[i].Text, screen.ClueText(i));
                Assert.AreEqual(offer.Clues[i].Bad ? view.alert : view.button, screen.DotColor(i), "clue " + i);
            }
        }

        [Test]
        public void TheBackArrow_OnlySaysItLeft()
        {
            Open(Slick, 95);

            screen.BackButton.onClick.Invoke();

            Assert.AreEqual((1, 0, 0), (left, refused, lent));
        }

        [TestCase(1080f, 2400f, 95)]
        [TestCase(1080f, 1920f, 95)]
        [TestCase(1080f, 2400f, 5)]
        [TestCase(1080f, 1920f, 5)]
        public void EveryText_FitsItsPlace(float width, float height, int money)
        {
            foreach (int room in new[] { Nico, Tom, Slick })
            {
                Open(room, money, true, width, height);
                TalkChecks.EveryTextFits(screen);
            }
        }

        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open(Slick, 95);
            TalkChecks.TooWideWordsGetSmaller(screen, "SpeechWords", "Noticed", "ClueText", "RefuseLabel");
        }
    }
}
