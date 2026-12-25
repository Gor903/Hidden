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
    public class KitScreenTests
    {
        KitScreen screen;
        MemoryWardrobeStore store;

        void Open(string money)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<KitScreen>(FindObjectsInactive.Include);
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            store = new MemoryWardrobeStore { Text = "1|money=" + money };
            screen.Bind(new KitModel(new PlayerSave(store, TestEconomy.Def())));
            screen.Open();
        }

        [Test]
        public void EveryCard_ShowsItsPrice_OrThatItIsComing()
        {
            Open("cash:100");
            Assert.AreEqual("100", screen.BalanceText);
            foreach (KitItemDef item in KitCatalogue.All)
            {
                string expected = item.Ready ? MoneyText.Of(TestEconomy.Def().Price(item.Item)) : "Coming soon";
                Assert.AreEqual(expected, screen.PriceText(item.Item), item.Id);
                screen.CardButton(item.Item).onClick.Invoke();
                Assert.AreEqual(item.Ready, screen.BuyButton.interactable, item.Id);
            }
        }

        [Test]
        public void Buying_ShowsTheItem_AndPacksIt()
        {
            Open("cash:20");
            screen.CardButton(KitItem.Shock).onClick.Invoke();
            Assert.AreEqual("Buy for " + TestEconomy.ShockPrice, screen.BuyText);
            Assert.AreEqual("", screen.TagText(KitItem.Shock));
            Assert.AreEqual("", screen.ChoiceText);

            screen.BuyButton.onClick.Invoke();

            Assert.AreEqual((20 - TestEconomy.ShockPrice).ToString(), screen.BalanceText);
            Assert.AreEqual("You have 1", screen.TagText(KitItem.Shock));
            Assert.AreEqual("Taking 1", screen.TakenText(KitItem.Shock));
            Assert.AreEqual("Leave behind", screen.ChoiceText);
            Assert.IsFalse(screen.BuyButton.interactable, "9 is too little for a second one");
            Assert.AreEqual(1, store.Saves);

            screen.ChoiceButton.onClick.Invoke();
            Assert.AreEqual("", screen.TakenText(KitItem.Shock));
        }

        [Test]
        public void EveryText_FitsItsPlace()
        {
            Open("cash:1000,bottle:5,shock:5,take:bottle.shock");
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                Rect box = text.rectTransform.rect;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else if (text.horizontalOverflow == HorizontalWrapMode.Overflow) Assert.LessOrEqual(text.preferredWidth, box.width + 1f, text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredHeight, box.height + 1f, text.name + ": " + text.text);
            }
        }

        [Test]
        public void TheLongestInfo_FitsItsPlace()
        {
            Open("cash:0");
            foreach (KitItemDef item in KitCatalogue.All)
            {
                screen.CardButton(item.Item).onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                Text info = screen.GetComponentsInChildren<Text>().First(t => t.name == "Info");
                Assert.IsTrue(ShowsAll(info), item.Id);
            }
        }

        // A longer text stands in for a phone's wider font.
        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open("cash:0");
            Text info = screen.GetComponentsInChildren<Text>().First(t => t.name == "Info");
            info.text = info.text + " " + info.text;
            Assert.Greater(info.preferredHeight, info.rectTransform.rect.height, "the setup needs a text that does not fit");
            Assert.IsTrue(ShowsAll(info));
        }

        static bool ShowsAll(Text text)
        {
            var drawn = new TextGenerator();
            drawn.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            return drawn.characterCountVisible == text.text.Length;
        }
    }
}
