using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class HomeScreenTests
    {
        const int MostCopies = 8;
        const float Eps = 0.5f;

        HomeScreen screen;
        Canvas canvas;

        void Open(float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<HomeScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no home screen; run tools/bootstrap.sh setup");
            canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            screen.Bind();
            screen.Wear(Look.Default);
            screen.ShowMoney(95);
            screen.Show();
        }

        [Test]
        public void TheHintLine_ShowsWhatItIsTold_AndStartsWithTheHowTo()
        {
            Open();
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), screen.HintText);

            screen.ShowHint("Bring the radio to Nico");

            Assert.AreEqual("Bring the radio to Nico", screen.HintText);
        }

        [Test]
        public void TheFourButtons_AskForTheirThing()
        {
            Open();
            string heard = "";
            screen.EscapeRequested += () => heard += "escape ";
            screen.JobsRequested += () => heard += "jobs ";
            screen.KitRequested += () => heard += "kit ";
            screen.ShopRequested += () => heard += "shop ";

            screen.EscapeButton.onClick.Invoke();
            screen.JobsButton.onClick.Invoke();
            screen.KitButton.onClick.Invoke();
            screen.ShopButton.onClick.Invoke();

            Assert.AreEqual("escape jobs kit shop ", heard);
            Assert.AreEqual("Choose a level", screen.EscapeLevelText);
            Assert.AreEqual("Prison", screen.TitleText);
            Assert.AreEqual("95", screen.BalanceText);
            screen.Hide();
            Assert.IsFalse(screen.IsOpen);
        }

        [Test]
        public void TheNames_AreAllThere()
        {
            Open();
            Assert.AreEqual("Your cell", screen.TagText(0));
            for (int room = 1; room < PrisonMap.Rooms; room++) Assert.AreEqual(Strings.Get(Roster.NameKeys[room]), screen.TagText(room), "room " + room);
            Assert.AreEqual("You", screen.YouText);
        }

        [Test]
        public void TheYouTag_FollowsThePlayer()
        {
            Open();
            screen.MoveYou(new Vec2(6.5f, 10f));
            Vector2 before = screen.YouPosition;

            screen.MoveYou(new Vec2(7.5f, 10f));

            Assert.AreEqual(PrisonPlan.PixelX(7.5f) - PrisonPlan.PixelX(6.5f), screen.YouPosition.x - before.x, Eps);
            Assert.AreEqual(before.y, screen.YouPosition.y, Eps);
        }

        [Test]
        public void ThePopup_SaysWhatWasLost_AndOnlyWhenSomethingWas()
        {
            Open();
            Assert.IsFalse(screen.SeenOpen);
            int read = 0;
            screen.SeenRead += () => read++;

            screen.ShowSeen(true);
            Assert.IsTrue(screen.SeenOpen);
            Assert.AreEqual("Back to your cell!", screen.SeenTitleText);
            StringAssert.Contains("This request is gone", screen.SeenText);

            screen.ShowSeen(false);
            StringAssert.Contains("In any cell you are safe.", screen.SeenText);
            StringAssert.DoesNotContain("request is gone", screen.SeenText);

            screen.OkButton.onClick.Invoke();
            Assert.IsFalse(screen.SeenOpen);
            Assert.AreEqual(1, read);
        }

        [Test]
        public void ThePopup_CoversTheButtons()
        {
            Open();
            screen.ShowSeen(true);
            Canvas.ForceUpdateCanvases();
            var cover = (RectTransform)screen.SeenCover;
            Assert.IsTrue(cover.GetComponent<Graphic>().raycastTarget, "the cover takes the touches");
            foreach (Button button in new[] { screen.EscapeButton, screen.JobsButton, screen.KitButton, screen.ShopButton })
            {
                var rect = (RectTransform)button.transform;
                Assert.IsTrue(Covers(cover, rect), button.name + " is not under the cover");
                Assert.Greater(Order(cover), Order(rect), button.name + " is drawn over the cover");
            }
        }

        // The index of the branch under the screen's safe area that holds the thing, so draw order can be compared.
        static int Order(Transform t)
        {
            while (t.parent != null && t.parent.name != "SafeArea") t = t.parent;
            return t.GetSiblingIndex();
        }

        static bool Covers(RectTransform outer, RectTransform inner)
        {
            var corners = new Vector3[4];
            inner.GetWorldCorners(corners);
            var big = new Vector3[4];
            outer.GetWorldCorners(big);
            return corners.All(c => c.x >= big[0].x - Eps && c.x <= big[2].x + Eps && c.y >= big[0].y - Eps && c.y <= big[2].y + Eps);
        }

        static Rect WorldBox(IEnumerable<RectTransform> rects)
        {
            var corners = new Vector3[4];
            Rect box = default;
            bool first = true;
            foreach (RectTransform rect in rects)
            {
                rect.GetWorldCorners(corners);
                var one = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                box = first ? one : Rect.MinMaxRect(Mathf.Min(box.xMin, one.xMin), Mathf.Min(box.yMin, one.yMin), Mathf.Max(box.xMax, one.xMax), Mathf.Max(box.yMax, one.yMax));
                first = false;
            }
            return box;
        }

        Transform PopupPart(string name) => screen.transform.Find("SafeArea/Seen/Popup/" + name);

        static Rect FigureBox(Transform figure) =>
            WorldBox(figure.GetComponentsInChildren<Image>().Where(i => i.enabled && i.sprite != null).Select(i => i.rectTransform));

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void ThePopupsFigures_AndTheirSign_LieInsideItsPanel(float width, float height)
        {
            Open(width, height);
            screen.ShowSeen(true);
            screen.Relayout();
            Canvas.ForceUpdateCanvases();

            Rect panel = WorldBox(new[] { (RectTransform)PopupPart("Guard").parent });
            Rect guard = FigureBox(PopupPart("Guard"));
            Rect player = FigureBox(PopupPart("Player"));
            Rect sign = WorldBox(new[] { (RectTransform)PopupPart("Alert") });

            foreach (Rect box in new[] { guard, player, sign })
                Assert.IsTrue(panel.xMin <= box.xMin + Eps && panel.xMax >= box.xMax - Eps && panel.yMin <= box.yMin + Eps && panel.yMax >= box.yMax - Eps, "outside the panel: " + box + " in " + panel);
            Assert.Less(guard.center.x, sign.center.x, "the sign sits between the heads");
            Assert.Greater(player.center.x + player.width / 2f, sign.center.x);
            Assert.Greater(sign.center.y, panel.yMax - panel.height * 0.35f, "near the top of the panel, over the heads and not the chests");
        }

        [Test]
        public void ThePopupsFigures_HoldTheirArmsAsInTheConcept()
        {
            Open();
            screen.ShowSeen(true);

            Assert.AreEqual(-10f, Mathf.DeltaAngle(0f, PopupPart("Guard/NearArm").localEulerAngles.z), Eps, "the guard's far side hangs a little out");
            Assert.AreEqual(62f, Mathf.DeltaAngle(0f, PopupPart("Guard/FarArm").localEulerAngles.z), Eps, "and his other hand reaches to the prisoner");
            Assert.AreEqual(-20f, Mathf.DeltaAngle(0f, PopupPart("Player/NearArm").localEulerAngles.z), Eps);
            Assert.AreEqual(20f, Mathf.DeltaAngle(0f, PopupPart("Player/FarArm").localEulerAngles.z), Eps);
        }

        [Test]
        public void TheMiddle_TakesNoTouch_OnlyTheButtonsDo()
        {
            Open();
            foreach (Graphic graphic in screen.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget))
                Assert.IsNotNull(graphic.GetComponentInParent<Button>(), graphic.name + " would stop the stick");
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryText_FitsItsPlace(float width, float height)
        {
            Open(width, height);
            screen.ShowSeen(true);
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
            Open();
            screen.ShowSeen(true);
            foreach (string name in new[] { "SeenText", "Hint", "EscapeLabel" })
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
