using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The level label, the balance, the hearts and the end-of-attempt panel; every word comes from the Strings table.
    public sealed class Hud : MonoBehaviour
    {
        const float MoneyGap = 56f;
        const float BillGap = 12f;

        [SerializeField] Text levelLabel;
        [SerializeField] Image moneyBill;
        [SerializeField] Text moneyLabel;
        [SerializeField] RectTransform heartRow;
        [SerializeField] Sprite heartSprite;
        [SerializeField] float heartSize;
        [SerializeField] float heartSpacing;
        [SerializeField] GameObject caughtPanel;
        [SerializeField] Text caughtTitle;
        [SerializeField] Button caughtButton;
        [SerializeField] Text caughtButtonLabel;
        [SerializeField] Button caughtShopButton;
        [SerializeField] Text caughtShopLabel;
        [SerializeField] Button caughtKitButton;
        [SerializeField] Text caughtKitLabel;

        Image[] hearts = new Image[0];
        ViewConfig view;

        public event Action RestartRequested;
        public event Action ShopRequested;
        public event Action KitRequested;

        public GameObject CaughtPanel => caughtPanel;
        public Button CaughtButton => caughtButton;
        public Button CaughtShopButton => caughtShopButton;
        public Button CaughtKitButton => caughtKitButton;
        public Image MoneyBill => moneyBill;
        public Text MoneyLabel => moneyLabel;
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
            caughtShopLabel.text = Strings.Get(Strings.Key.Shop);
            caughtKitLabel.text = Strings.Get(Strings.Key.EscapeKit);
            PlaceMoney(lives);

            Listen(caughtButton, RaiseRestart);
            Listen(caughtShopButton, RaiseShop);
            Listen(caughtKitButton, RaiseKit);
            Hide();
        }

        // Called only when the count changes, so the row is never rebuilt or recoloured per frame.
        public void ShowLives(int lives)
        {
            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < lives ? view.lifeLeft : view.lifeLost;
        }

        // Called only when the balance changes, so the text is never built per frame.
        public void ShowMoney(int amount) => moneyLabel.text = MoneyText.Of(amount);

        // Between the level label and the hearts; a long number shrinks instead of running into them.
        void PlaceMoney(int lives)
        {
            float x = levelLabel.rectTransform.offsetMin.x + levelLabel.preferredWidth + MoneyGap;
            moneyBill.rectTransform.anchoredPosition = new Vector2(x, 0f);
            RectTransform label = moneyLabel.rectTransform;
            label.offsetMin = new Vector2(x + moneyBill.rectTransform.sizeDelta.x + BillGap, label.offsetMin.y);
            label.offsetMax = new Vector2(heartRow.offsetMax.x - lives * heartSpacing, label.offsetMax.y);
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
        }

        public void Hide()
        {
            caughtPanel.SetActive(false);
        }

        static void Listen(Button button, UnityEngine.Events.UnityAction pressed)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(pressed);
        }

        void RaiseKit() => KitRequested?.Invoke();

        void RaiseShop() => ShopRequested?.Invoke();

        void RaiseRestart() => RestartRequested?.Invoke();
    }
}
