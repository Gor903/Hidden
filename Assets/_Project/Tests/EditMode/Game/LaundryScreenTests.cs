using System.Linq;
using System.Reflection;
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
    public class LaundryScreenTests
    {
        const ulong Seed = 7;
        const int Each = 4;
        const int Pay = 20;
        const float Tick = 1f / 60f;
        const float GlideSeconds = 5f;
        const int WarmUp = 5;
        const int Measured = 30;
        const int MostCopies = 8;
        const float Eps = 1f;

        LaundryScreen screen;
        LaundrySort sort;
        LaundryLayout layout;
        int finished;
        int left;
        bool leftDone;

        void Open(float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<LaundryScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no laundry screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            screen.Bind();
            sort = new LaundrySort(Each, Seed);
            finished = left = 0;
            screen.Finished += () => finished++;
            screen.Left += done =>
            {
                left++;
                leftDone = done;
            };
            screen.Open(sort, Pay);
            layout = screen.Layout;
        }

        static Vector2 Middle(Box box) => new Vector2(box.X + box.W / 2f, box.Y + box.H / 2f);

        Vector2 OverBasket(int basket) => Middle(layout.Basket(basket));

        int KindAtTheFront() => (int)sort.KindOf(sort.At(0));

        void Settle() => screen.Step(GlideSeconds);

        void SortOne(bool rightBasket = true)
        {
            int kind = KindAtTheFront();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));
            screen.Drag(OverBasket(rightBasket ? kind : (kind + 1) % LaundryLayout.Baskets));
            screen.Release(OverBasket(rightBasket ? kind : (kind + 1) % LaundryLayout.Baskets));
        }

        [Test]
        public void ThePieceInTheRightBasket_Counts()
        {
            Open();
            int kind = KindAtTheFront();
            Assert.AreEqual("Sorted 0 of 12", screen.SortedText);

            SortOne();

            Assert.AreEqual(1, sort.Sorted);
            Assert.AreEqual("Sorted 1 of 12", screen.SortedText);
            Assert.AreEqual(1, screen.BasketCount(kind));
            Assert.IsFalse(screen.IsHolding);
            Assert.AreEqual(1f / 12f, screen.BarShare, 1e-3f);
            Vector2 start = screen.PiecePosition(0);
            Assert.AreEqual(Middle(layout.Piece(1)).x, start.x, Eps, "the next piece starts one place back");

            Settle();

            Assert.AreEqual(Middle(layout.Piece(0)).x, screen.PiecePosition(0).x, Eps, "and slides into the nearest place");
        }

        [Test]
        public void TheWrongBasket_SendsItBack()
        {
            Open();
            int kind = KindAtTheFront();

            SortOne(rightBasket: false);

            Assert.AreEqual(0, sort.Sorted);
            Assert.AreEqual(kind, KindAtTheFront(), "the same piece is still in front");
            Assert.IsFalse(screen.IsHolding);
            Settle();
            Assert.AreEqual(Middle(layout.Piece(0)).x, screen.PiecePosition(0).x, Eps);
            Assert.AreEqual(Middle(layout.Piece(0)).y, screen.PiecePosition(0).y, Eps);
        }

        [Test]
        public void LettingGoOverTheBelt_SendsItBack()
        {
            Open();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));

            screen.Release(new Vector2(layout.Basket(0).X + 10f, layout.Belt.Y));

            Assert.AreEqual(0, sort.Sorted);
            Assert.IsFalse(screen.IsHolding);
        }

        [Test]
        public void ASecondFinger_IsIgnored()
        {
            Open();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0)), 0));
            Assert.IsFalse(screen.Grab(Middle(layout.Piece(1)), 1));

            Vector2 held = screen.PiecePosition(0);
            screen.Drag(OverBasket(2), 1);
            Assert.AreEqual(held, screen.PiecePosition(0), "only the first finger moves it");
            screen.Release(OverBasket(KindAtTheFront()), 1);
            Assert.IsTrue(screen.IsHolding, "and only it lets go");

            screen.Release(OverBasket(KindAtTheFront()), 0);
            Assert.AreEqual(1, sort.Sorted);
        }

        [Test]
        public void TheLastPiece_FinishesOnce_AndShowsThePay()
        {
            Open();
            for (int i = 0; i < sort.Total; i++)
            {
                Assert.AreEqual(0, finished, "not before the last one");
                SortOne();
                Settle();
            }

            Assert.AreEqual(1, finished);
            Assert.IsTrue(sort.Done);
            Assert.AreEqual("All sorted! You earned " + Pay, screen.SortedText);
            Assert.IsTrue(screen.OkButton.gameObject.activeInHierarchy);
            Assert.IsFalse(screen.HintVisible);
            Assert.IsFalse(screen.Grab(Middle(layout.Piece(0))), "nothing is left to take");

            screen.OkButton.onClick.Invoke();
            Assert.AreEqual(1, left);
            Assert.IsTrue(leftDone);
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void Leaving_SaysItWasNotFinished()
        {
            Open();
            SortOne();

            screen.BackButton.onClick.Invoke();

            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(1, left);
            Assert.IsFalse(leftDone);
            Assert.AreEqual(0, finished);
        }

        [Test]
        public void ALostFocus_OrAPause_PutsTheHeldPieceBack([Values("OnApplicationFocus", "OnApplicationPause")] string message)
        {
            Open();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));
            screen.Drag(OverBasket(1));
            Assert.IsTrue(screen.IsHolding);

            typeof(LaundryScreen).GetMethod(message, BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(screen, new object[] { message == "OnApplicationPause" });

            Assert.IsFalse(screen.IsHolding);
            Assert.AreEqual(-1, screen.FramedBasket);
            Assert.AreEqual(0, sort.Sorted);
        }

        [Test]
        public void GainingFocus_LeavesTheHeldPieceAlone()
        {
            Open();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));

            typeof(LaundryScreen).GetMethod("OnApplicationFocus", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(screen, new object[] { true });

            Assert.IsTrue(screen.IsHolding);
        }

        [Test]
        public void TheDashedFrame_ShowsOnlyOverTheBasketTheHeldPieceWouldDropInto()
        {
            Open();
            Assert.AreEqual(-1, screen.FramedBasket);
            Assert.IsFalse(screen.FrameGraphic.gameObject.activeSelf);
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));
            Assert.AreEqual(-1, screen.FramedBasket, "held on the belt, over no basket");

            screen.Drag(OverBasket(1));
            Assert.AreEqual(1, screen.FramedBasket);
            Assert.IsTrue(screen.FrameGraphic.gameObject.activeSelf);
            var rect = (RectTransform)screen.FrameGraphic.transform;
            Box want = layout.BasketFrame(1);
            Assert.AreEqual(want.X, rect.anchoredPosition.x, Eps);
            Assert.AreEqual(-want.Y, rect.anchoredPosition.y, Eps);
            Assert.AreEqual(want.W, rect.sizeDelta.x, Eps);
            Assert.AreEqual(want.H, rect.sizeDelta.y, Eps);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view.button, screen.FrameGraphic.color, "the concept's light green");

            screen.Drag(OverBasket(2));
            Assert.AreEqual(2, screen.FramedBasket);
            Assert.AreEqual(layout.BasketFrame(2).X, rect.anchoredPosition.x, Eps);

            screen.Drag(new Vector2(layout.Basket(0).X, layout.Belt.Y));
            Assert.AreEqual(-1, screen.FramedBasket);
            Assert.IsFalse(screen.FrameGraphic.gameObject.activeSelf);

            screen.Drag(OverBasket(0));
            screen.Release(OverBasket(0));
            Assert.AreEqual(-1, screen.FramedBasket, "gone as soon as the piece is let go");
            Assert.IsFalse(screen.FrameGraphic.gameObject.activeSelf);
        }

        Image Cap(string name) => screen.transform.Find("SafeArea/" + name).GetComponent<Image>();

        [Test]
        public void TheBar_HasRoundEnds_OnTheTrackAndOnTheFill()
        {
            Open();
            Box bar = layout.Bar;
            Sprite disc = AssetDatabase.LoadAssetAtPath<ShopArtSet>(FigureArtBuilder.ShopSetPath).ui_disc;

            void AssertRound(string name)
            {
                foreach (string end in new[] { "CapLeft", "CapRight" })
                {
                    Image cap = Cap(name + end);
                    Assert.AreSame(disc, cap.sprite, name + end);
                    Assert.AreEqual(bar.H, ((RectTransform)cap.transform).sizeDelta.x, Eps, name + end);
                    Assert.AreEqual(bar.H, ((RectTransform)cap.transform).sizeDelta.y, Eps, name + end);
                }
            }

            AssertRound("Track");
            var trackRight = (RectTransform)Cap("TrackCapRight").transform;
            Assert.AreEqual(bar.X + bar.W, trackRight.anchoredPosition.x + trackRight.sizeDelta.x, Eps, "the track ends where the layout says");
            Assert.IsFalse(Cap("FillCapLeft").gameObject.activeSelf, "nothing is sorted yet, so the fill is not placed");

            SortOne();
            AssertRound("Fill");
            Assert.IsTrue(Cap("FillCapLeft").gameObject.activeSelf);
            var fillRight = (RectTransform)Cap("FillCapRight").transform;
            Assert.AreEqual(bar.X + Mathf.Max(bar.W / 12f, bar.H), fillRight.anchoredPosition.x + fillRight.sizeDelta.x, Eps);
        }

        [Test]
        public void ANewScreenSize_KeepsWhatIsInTheBaskets_AndTheCount_AndSendsTheHeldPieceBack()
        {
            Open();
            int kind = KindAtTheFront();
            SortOne();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));
            Assert.IsTrue(screen.IsHolding);
            float basketY = layout.Basket(0).Y;

            ((RectTransform)Object.FindAnyObjectByType<Canvas>().transform).sizeDelta = new Vector2(1080f, 1920f);
            Canvas.ForceUpdateCanvases();
            screen.Refit();

            Assert.Greater(Mathf.Abs(basketY - screen.Layout.Basket(0).Y), Eps, "the layout follows the new size");
            Assert.IsFalse(screen.IsHolding, "a held piece goes back when the size changes");
            Assert.AreEqual(1, screen.BasketCount(kind));
            Assert.AreEqual("Sorted 1 of 12", screen.SortedText);
            Assert.AreEqual(1f / 12f, screen.BarShare, 1e-3f);
        }

        [Test]
        public void ALayoutThatChangesNothing_KeepsTheHeldPiece()
        {
            Open();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));

            screen.Refit();

            Assert.IsTrue(screen.IsHolding, "only a new screen size sends it back");
        }

        [Test]
        public void TheBeltRollers_StandWhereTheConceptPutsThem()
        {
            Open();

            for (int i = 0; i < LaundryLayout.Rollers; i++)
            {
                var roller = (RectTransform)screen.transform.Find("SafeArea/Roller" + i);
                var hub = (RectTransform)screen.transform.Find("SafeArea/RollerHub" + i);
                float centreX = 70f + 135f * i;
                Assert.AreEqual(centreX, roller.anchoredPosition.x + roller.sizeDelta.x / 2f, Eps, "roller " + i);
                Assert.AreEqual(1072f, -roller.anchoredPosition.y + roller.sizeDelta.y / 2f, Eps, "roller " + i);
                Assert.AreEqual(centreX, hub.anchoredPosition.x + hub.sizeDelta.x / 2f, Eps, "hub " + i);
                Assert.AreEqual(1072f, -hub.anchoredPosition.y + hub.sizeDelta.y / 2f, Eps, "hub " + i);
            }
        }

        [Test]
        public void TheClock_StopsWhenEverythingIsSorted()
        {
            Open();
            screen.Step(2.5f);
            Assert.AreEqual("2 s", screen.SecondsText);
            for (int i = 0; i < sort.Total; i++) SortOne();

            screen.Step(10f);

            Assert.AreEqual("2 s", screen.SecondsText);
        }

        [Test]
        public void AFrame_DoesNotAllocate()
        {
            Open();
            Assert.IsTrue(screen.Grab(Middle(layout.Piece(0))));
            Vector2 target = OverBasket(1);
            for (int i = 0; i < WarmUp; i++)
            {
                screen.Drag(target);
                screen.Step(Tick);
            }

            long allocations = Allocations.During(() =>
            {
                for (int i = 0; i < Measured; i++)
                {
                    screen.Drag(target + new Vector2(i, 0f));
                    screen.Step(Tick);
                }
            });

            Assert.AreEqual(0L, allocations);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryText_FitsItsPlace(float width, float height)
        {
            Open(width, height);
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
            foreach (string name in new[] { "Hint", "Label0", "Sorted" })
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
