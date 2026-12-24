using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The level label, the hearts and the two end-of-attempt panels; every word comes from the Strings table.
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] Text levelLabel;
        [SerializeField] RectTransform heartRow;
        [SerializeField] Sprite heartSprite;
        [SerializeField] float heartSize;
        [SerializeField] float heartSpacing;
        [SerializeField] GameObject caughtPanel;
        [SerializeField] Text caughtTitle;
        [SerializeField] Button caughtButton;
        [SerializeField] Text caughtButtonLabel;
        [SerializeField] GameObject escapedPanel;
        [SerializeField] Text escapedTitle;
        [SerializeField] Button escapedButton;
        [SerializeField] Text escapedButtonLabel;

        Image[] hearts = new Image[0];
        ViewConfig view;

        public event Action RestartRequested;

        public GameObject CaughtPanel => caughtPanel;
        public GameObject EscapedPanel => escapedPanel;
        public Button CaughtButton => caughtButton;
        public Button EscapedButton => escapedButton;
        public RectTransform HeartRow => heartRow;
        public int HeartCount => hearts.Length;

        public Color HeartColour(int index) => hearts[index].color;

        public void Bind(int levelNumber, int lives, ViewConfig view)
        {
            this.view = view;
            BuildHearts(lives);
            ShowLives(lives);
            levelLabel.text = Strings.Get(Strings.Key.LevelNumber, levelNumber);
            caughtButtonLabel.text = Strings.Get(Strings.Key.TryAgain);
            escapedTitle.text = Strings.Get(Strings.Key.Escaped);
            escapedButtonLabel.text = Strings.Get(Strings.Key.PlayAgain);

            caughtButton.onClick.RemoveAllListeners();
            escapedButton.onClick.RemoveAllListeners();
            caughtButton.onClick.AddListener(RaiseRestart);
            escapedButton.onClick.AddListener(RaiseRestart);
            Hide();
        }

        // Called only when the count changes, so the row is never rebuilt or recoloured per frame.
        public void ShowLives(int lives)
        {
            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < lives ? view.lifeLeft : view.lifeLost;
        }

        void BuildHearts(int count)
        {
            ViewUtil.DiscardChildren(heartRow);
            hearts = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Heart" + i, typeof(RectTransform));
                var rect = (RectTransform)go.transform;
                rect.SetParent(heartRow, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.sizeDelta = new Vector2(heartSize, heartSize);
                rect.anchoredPosition = new Vector2(-(count - 1 - i) * heartSpacing, 0f);
                hearts[i] = go.AddComponent<Image>();
                hearts[i].sprite = heartSprite;
                hearts[i].raycastTarget = false;
            }
        }

        public void Show(Outcome outcome)
        {
            caughtTitle.text = Strings.Get(outcome == Outcome.Shot ? Strings.Key.Shot : Strings.Key.Caught);
            caughtPanel.SetActive(outcome == Outcome.Caught || outcome == Outcome.Shot);
            escapedPanel.SetActive(outcome == Outcome.Won);
        }

        public void Hide()
        {
            caughtPanel.SetActive(false);
            escapedPanel.SetActive(false);
        }

        void RaiseRestart() => RestartRequested?.Invoke();
    }
}
