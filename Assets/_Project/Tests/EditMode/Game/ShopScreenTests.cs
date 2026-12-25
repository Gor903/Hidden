using System.Collections.Generic;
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
    public class ShopScreenTests
    {
        const float Slack = 0.05f;

        ShopScreen screen;
        ShopModel model;
        MemoryWardrobeStore store;

        void AssertHasTabs() => Assert.AreEqual(ShopTab.All.Count, screen.TabCount, "no tabs, so the loop would prove nothing");

        [SetUp]
        public void OpenTheShop()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<ShopScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no shop screen");
            Resize(1080f, 2400f);
            Use(new EditorPurchaseService());
        }

        // A canvas in the world has the size it is given, whatever window the tests run in.
        void Resize(float width, float height)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
        }

        void Use(IPurchaseService purchases, string saved = null, IReadOnlyList<ShopTab> tabs = null)
        {
            store = new MemoryWardrobeStore { Text = saved };
            model = new ShopModel(new PlayerSave(store, TestEconomy.Def()), purchases, tabs);
            screen.Bind(model);
            screen.Open();
        }

        void PressTab(int index)
        {
            Assert.Less(index, screen.TabCount, "no such tab");
            screen.TabButton(index).onClick.Invoke();
        }

        void Tap(string id)
        {
            Assert.IsNotNull(screen.CardButton(id), "no card for " + id);
            screen.CardButton(id).onClick.Invoke();
        }

        Image Preview(string part) => screen.transform.GetComponentsInChildren<RectMask2D>().First(m => m.name == "Preview")
            .transform.Find("Figure/" + part).GetComponent<Image>();

        [Test]
        public void Tabs_ShowACardForEveryItem()
        {
            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual(ShopTab.All.Count, screen.TabCount);
            var counts = new List<int>();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                counts.Add(screen.CardCount);
                foreach (ItemDef item in Catalogue.InSlot(ShopTab.All[i].Slot)) Assert.IsTrue(screen.CardButton(item.Id).gameObject.activeInHierarchy, item.Id);
            }
            CollectionAssert.AreEqual(new[] { 5, 5, 6, 5 }, counts);
        }

        [Test]
        public void AFifthTab_WorksWithoutAnyOtherChange()
        {
            Use(new EditorPurchaseService(), null, ShopTab.All.Concat(new[] { new ShopTab(Strings.Key.Shop, ItemSlot.Cap) }).ToArray());

            Assert.AreEqual(5, screen.TabCount);
            PressTab(4);

            Assert.AreSame(model.Tabs[4], model.Tab);
            Assert.AreEqual(6, screen.CardCount);
            AssertInside();
        }

        [Test]
        public void OnTags_FollowWhatIsWorn_NotWhatIsShown()
        {
            Assert.IsTrue(screen.IsTagged("skin_tone_1"));
            Tap("skin_tone_4");
            Assert.IsFalse(screen.IsTagged("skin_tone_4"), "only tried on");
            Assert.IsTrue(screen.IsTagged("skin_tone_1"));

            screen.ActionButton.onClick.Invoke();

            Assert.IsTrue(screen.IsTagged("skin_tone_4"));
            Assert.IsFalse(screen.IsTagged("skin_tone_1"));
        }

        [Test]
        public void ATap_ChangesThePreview_AndSavesNothing()
        {
            Tap("skin_tone_4");
            Assert.AreEqual("skin_tone_4_headFront", Preview("Head").sprite.name);

            PressTab(1);
            Tap("outfit_ninja");
            Assert.AreEqual("skin_tone_4_hoodFront", Preview("Head").sprite.name, "the tone stays on under the hood");
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void PriceLine_SaysFreeYoursOrThePrice()
        {
            Use(new EditorPurchaseService(), "1|owned=skin_tone_2|worn=");

            Assert.AreEqual("Free", screen.PriceText("skin_tone_1"));
            Assert.AreEqual("Yours", screen.PriceText("skin_tone_2"));
            Assert.AreEqual("$1.99", screen.PriceText("skin_tone_3"));
        }

        [Test]
        public void TheActionButton_FollowsTheModel()
        {
            Assert.AreEqual("In use", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.interactable);

            PressTab(3);
            Assert.IsFalse(screen.ActionButton.gameObject.activeSelf, "nothing is selected");

            Tap("extra_gold_chain");
            Assert.AreEqual("Buy for $1.99", screen.ActionText);
            Assert.IsTrue(screen.ActionButton.interactable);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Take off", screen.ActionText);
            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Use", screen.ActionText);
        }

        [Test]
        public void WithoutPrices_NothingCanBeBought_UntilTheyArrive()
        {
            var purchases = new EditorPurchaseService(pricesKnown: false);
            Use(purchases);
            Tap("skin_tone_4");
            Assert.IsFalse(screen.ActionButton.gameObject.activeSelf);
            Assert.AreEqual("", screen.PriceText("skin_tone_4"));

            purchases.ShowPrices();

            Assert.IsTrue(screen.ActionButton.gameObject.activeSelf);
            Assert.AreEqual("$1.99", screen.PriceText("skin_tone_4"));
        }

        [Test]
        public void APlayersBuild_ShowsNoPriceAndNoBuyButtonAnywhere()
        {
            Use(new NullPurchaseService());
            AssertHasTabs();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                foreach (ItemDef item in Catalogue.InSlot(ShopTab.All[i].Slot).Where(item => !item.Free))
                {
                    Tap(item.Id);
                    Assert.AreEqual("", screen.PriceText(item.Id));
                    Assert.IsFalse(screen.ActionButton.gameObject.activeSelf, item.Id);
                    screen.ActionButton.onClick.Invoke();
                    screen.RestoreButton.onClick.Invoke();
                }
            }
            Assert.AreEqual(Look.Default, model.Worn);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void TheMessage_ShowsAfterBuying_AndTimesOut()
        {
            float seconds = new ShopConfig().messageSeconds;
            PressTab(3);
            Tap("extra_gold_chain");
            Assert.AreEqual("", screen.Message);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Gold chain is yours!", screen.Message);

            screen.Tick(seconds * 0.9f);
            Assert.AreEqual("Gold chain is yours!", screen.Message);
            screen.Tick(seconds * 0.2f);
            Assert.AreEqual("", screen.Message);
        }

        [Test]
        public void Back_ClosesOnce_AndDropsTryOns()
        {
            int closed = 0;
            screen.Closed += () => closed++;
            Tap("skin_tone_4");

            screen.BackButton.onClick.Invoke();

            Assert.AreEqual(1, closed);
            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(Look.Default, model.Shown);

            screen.Open();
            Assert.AreEqual("skin_tone_1_headFront", Preview("Head").sprite.name);
        }

        [Test]
        public void Arrows_TurnHimThroughAllFourSides()
        {
            var seen = new List<Facing4> { screen.Facing };
            for (int i = 0; i < 4; i++)
            {
                screen.TurnRightButton.onClick.Invoke();
                seen.Add(screen.Facing);
            }
            CollectionAssert.AreEqual(new[] { Facing4.Front, Facing4.Left, Facing4.Back, Facing4.Right, Facing4.Front }, seen);

            screen.TurnLeftButton.onClick.Invoke();
            Assert.AreEqual(Facing4.Right, screen.Facing);
            Assert.AreEqual("skin_tone_1_headSide", Preview("Head").sprite.name);
            Assert.AreEqual(-1f, Preview("Head").rectTransform.localScale.x, 1e-3f);
        }

        void AssertInside()
        {
            var area = (RectTransform)screen.GetComponentInChildren<SafeAreaFitter>(true).transform;
            Rect inside = area.rect;
            var corners = new Vector3[4];
            foreach (Button button in screen.GetComponentsInChildren<Button>())
            {
                Assert.IsTrue(button.transform.IsChildOf(area), button.name + " ignores the safe area");
                ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector3 p = area.InverseTransformPoint(corner);
                    Assert.IsTrue(p.x >= inside.xMin - Slack && p.x <= inside.xMax + Slack && p.y >= inside.yMin - Slack && p.y <= inside.yMax + Slack,
                        button.name + " leaves the safe area");
                }
            }
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1600f, 2560f)]
        public void EverythingToTap_SitsInsideTheSafeArea(float width, float height)
        {
            Resize(width, height);
            screen.Relayout();
            AssertHasTabs();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                Assert.GreaterOrEqual(screen.GetComponentsInChildren<Button>().Length, 5 + screen.CardCount);
                AssertInside();
            }
        }

        [Test]
        public void Touches_StopAtTheShopsOwnBackground()
        {
            Transform first = screen.transform.GetChild(0);
            var background = first.GetComponent<Image>();
            var rect = (RectTransform)first;

            Assert.IsTrue(background.raycastTarget, "a touch would reach the panel behind");
            Assert.AreEqual(1f, background.color.a);
            Assert.AreEqual(((RectTransform)screen.transform).rect.size, rect.rect.size);
        }

        [Test]
        public void EveryWord_ComesFromTheStringsTable()
        {
            AssertHasTabs();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                foreach (Text text in screen.GetComponentsInChildren<Text>()) Assert.IsFalse(text.text.Contains("_"), "a key shows: " + text.text);
            }
        }
    }
}
