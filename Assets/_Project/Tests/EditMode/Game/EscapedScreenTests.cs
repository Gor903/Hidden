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
    public class EscapedScreenTests
    {
        EscapedScreen screen;

        static LevelReward Five() => new LevelReward(new[]
        {
            new RewardLine(RewardKind.Unseen, 30), new RewardLine(RewardKind.Hearts, 20, 3f), new RewardLine(RewardKind.Fast, 15, 30f),
            new RewardLine(RewardKind.Envelope, 25), new RewardLine(RewardKind.Stolen, 35, 1f),
        });

        void Open(int balance)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<EscapedScreen>(FindObjectsInactive.Include);
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            screen.Bind(2);
            screen.Wear(Look.Default);
            screen.ShowMoney(balance);
        }

        [Test]
        public void AWin_ListsWhatWasEarned_AndTheTotal()
        {
            Open(95);

            screen.Show(Five());

            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual("Level 2: escaped!", screen.TitleText);
            Assert.AreEqual("95", screen.BalanceText);
            Assert.AreEqual(5, screen.RowCount);
            string[] words = { "Nobody noticed you", "Finished with 3 hearts", "Escaped in 30 seconds", "Found the envelope", "Stolen from a guard" };
            string[] amounts = { "+30", "+20", "+15", "+25", "+35" };
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(words[i], screen.RowText(i), "row " + i);
                Assert.AreEqual(amounts[i], screen.RowAmount(i), "row " + i);
            }
            Assert.AreEqual("Together +125", screen.TotalText);
            Assert.AreEqual("", screen.NothingText);
        }

        [Test]
        public void OnlyWhatWasEarned_IsListed()
        {
            Open(0);

            screen.Show(new LevelReward(new[] { new RewardLine(RewardKind.Envelope, 13), new RewardLine(RewardKind.Stolen, 20, 2f) }));

            Assert.AreEqual(2, screen.RowCount);
            Assert.AreEqual("Found the envelope", screen.RowText(0));
            Assert.AreEqual("Stolen from 2 guards", screen.RowText(1));
            Assert.AreEqual("Together +33", screen.TotalText);
        }

        [Test]
        public void NothingEarned_SaysSo_WithoutATotal()
        {
            Open(95);
            foreach (LevelReward none in new[] { new LevelReward(new RewardLine[0]), null })
            {
                screen.Show(none);

                Assert.AreEqual(0, screen.RowCount);
                Assert.AreEqual("Nothing this time. Find the envelope or steal from a guard.", screen.NothingText);
                Assert.AreEqual("", screen.TotalText);
                Assert.IsTrue(screen.PlayAgainButton.gameObject.activeInHierarchy);
            }
        }

        [Test]
        public void TheThreeButtons_AskForTheirThing()
        {
            Open(0);
            screen.Show(Five());
            string heard = "";
            screen.PlayAgainRequested += () => heard += "play ";
            screen.KitRequested += () => heard += "kit ";
            screen.ShopRequested += () => heard += "shop ";

            screen.PlayAgainButton.onClick.Invoke();
            screen.KitButton.onClick.Invoke();
            screen.ShopButton.onClick.Invoke();

            Assert.AreEqual("play kit shop ", heard);
            screen.Hide();
            Assert.IsFalse(screen.IsOpen);
        }

        [Test]
        public void EveryText_FitsItsPlace()
        {
            Open(9999999);
            screen.Show(new LevelReward(new[]
            {
                new RewardLine(RewardKind.Unseen, 30), new RewardLine(RewardKind.Hearts, 20, 3f), new RewardLine(RewardKind.Fast, 15, 30f),
                new RewardLine(RewardKind.Envelope, 25), new RewardLine(RewardKind.Stolen, 1234, 3f),
            }));
            screen.Relayout();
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

        static bool ShowsAll(Text text)
        {
            var drawn = new TextGenerator();
            drawn.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            return drawn.characterCountVisible == text.text.Length;
        }
    }
}
