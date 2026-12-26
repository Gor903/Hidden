using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The levels in their order: what each still pays, what it needs, and the button that starts it; like the jobs list it builds its own children.
    public sealed class LevelsScreen : MonoBehaviour
    {
        const float BackIconUnits = 24f;
        // The concept's pixels.
        const float BalanceBillWidth = 82f;
        const float BillArtWidth = 38f;
        const float LockedAlpha = 0.55f;
        const int MostNeeds = 2;
        const int MostRewards = 3;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] Sprite square;
        [SerializeField] Sprite heart;
        [SerializeField] Font font;

        sealed class Reward
        {
            public RectTransform Root;
            public Image Icon;
            public Text Amount;
        }

        sealed class Need
        {
            public Image Frame, Icon;
            public Text Name, Owned;
        }

        sealed class Card
        {
            public int Index;
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Border, Frame, Bill;
            public Text Name, Line, Play, Buy, Price, Earn, Get;
            public Button PlayButton, BuyButton, EarnButton, GetButton;
            public Reward[] Rewards;
            public Need[] Needs;
        }

        PlayerSave save;
        LevelList list;
        ViewConfig view;
        LevelsLayout layout;
        RectTransform content;
        Vector2 laidOut;
        Card[] cards = new Card[0];
        Image header, backIcon, balanceBill;
        Text title, balance;
        int openedFrame;

        // The place in the list of the level he starts, from 0.
        public event Action<int> PlayRequested;
        public event Action EarnRequested;
        // The way to the shop's money tab; the list is hidden by whoever listens, as for the jobs.
        public event Action MoneyRequested;

        // Set by the game: false or unset leaves out Get money, so a build without a store has no dead end.
        public Func<bool> MoneyOnSale { get; set; }

        public bool IsOpen => gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public string BalanceText => balance.text;
        public int Count => cards.Length;

        public string NameText(int level) => cards[level].Name.text;
        public string LineText(int level) => cards[level].Line.text;
        public Button PlayButton(int level) => cards[level].PlayButton;
        public Button BuyButton(int level) => cards[level].BuyButton;
        public Button EarnButton(int level) => cards[level].EarnButton;
        public Button GetMoneyButton(int level) => cards[level].GetButton;
        public string PriceText(int level) => cards[level].Price.text;
        public string OwnedText(int level, int need) => cards[level].Needs[need].Owned.text;
        public Color OwnedColour(int level, int need) => cards[level].Needs[need].Owned.color;

        public int RewardsShown(int level)
        {
            int shown = 0;
            foreach (Reward reward in cards[level].Rewards)
                if (reward.Root.gameObject.activeSelf) shown++;
            return shown;
        }

        public void Bind(PlayerSave playerSave, LevelList levels)
        {
            if (save != null) save.Changed -= Refresh;
            ViewUtil.DiscardChildren(transform);
            save = playerSave;
            list = levels;
            view = config.view;
            layout = null;
            Build();
            save.Changed += Refresh;
        }

        void OnDestroy()
        {
            if (save != null) save.Changed -= Refresh;
        }

        public void Open()
        {
            openedFrame = Time.frameCount;
            gameObject.SetActive(true);
            Relayout();
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            // The press that closed the jobs over this list must not close the list too.
            if (Time.frameCount != openedFrame && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Hide();
                return;
            }
            if (content.rect.size != laidOut) Relayout();
        }

        void Build()
        {
            Image background = ShopUi.Picture(transform, "Background", square, view.background);
            ShopUi.Stretch(background.rectTransform);
            // Swallows every touch the screen itself does not use, so none reaches the prison behind.
            background.raycastTarget = true;
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, view.topBar);
            Image back = ShopUi.Picture(content, "Back", square, Color.clear);
            BackButton = ShopUi.Press(back, Hide);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.Escape));
            ShopUi.ShrinkToFit(title);
            balance = ShopUi.Words(content, "Balance", font, view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            cards = new Card[list == null ? 0 : list.Count];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(i);
        }

        Card BuildCard(int index)
        {
            var card = new Card { Index = index, Root = ShopUi.Node(content, "Level" + (index + 1)) };
            card.Group = card.Root.gameObject.AddComponent<CanvasGroup>();
            card.Border = ShopUi.Picture(card.Root, "Border", square, view.calm);
            card.Frame = ShopUi.Picture(card.Root, "Frame", square, view.wallFront);
            card.Name = Words(card.Root, "Name", view.text, TextAnchor.MiddleLeft);
            card.Name.text = Strings.Get(Strings.Key.LevelNumber, index + 1);
            card.Line = Words(card.Root, "Line", view.shop.muted, TextAnchor.MiddleLeft);

            card.Rewards = new Reward[MostRewards];
            for (int i = 0; i < MostRewards; i++)
            {
                var reward = new Reward { Root = ShopUi.Node(card.Root, "Reward" + i) };
                reward.Icon = ShopUi.Picture(reward.Root, "Icon", null, Color.white);
                reward.Icon.preserveAspect = true;
                reward.Amount = Words(reward.Root, "Amount", view.kit.money, TextAnchor.MiddleLeft);
                card.Rewards[i] = reward;
            }
            card.Needs = new Need[MostNeeds];
            for (int i = 0; i < MostNeeds; i++)
            {
                var need = new Need { Frame = ShopUi.Picture(card.Root, "Need" + i, square, view.background) };
                need.Icon = ShopUi.Picture(need.Frame.transform, "Icon", null, Color.white);
                need.Icon.preserveAspect = true;
                need.Name = Words(need.Frame.transform, "Name", view.text, TextAnchor.LowerLeft);
                need.Owned = Words(need.Frame.transform, "Owned", view.text, TextAnchor.UpperLeft);
                card.Needs[i] = need;
            }

            card.PlayButton = Press(card.Root, "Play", view.button, view.buttonText, Strings.Key.Play, () => PlayRequested?.Invoke(index), out card.Play);
            card.BuyButton = Press(card.Root, "Buy", view.button, view.buttonText, Strings.Key.BuyForMoney, () => list.BuyMissing(index), out card.Buy);
            card.Bill = ShopUi.Picture(card.BuyButton.transform, "Bill", art.ui_bill, Color.white);
            card.Price = Words(card.BuyButton.transform, "Price", view.buttonText, TextAnchor.MiddleLeft);
            card.EarnButton = Press(card.Root, "Earn", view.wall, view.text, Strings.Key.EarnMoney, () => EarnRequested?.Invoke(), out card.Earn);
            card.GetButton = Press(card.Root, "Get", view.button, view.buttonText, Strings.Key.GetMoney, () => MoneyRequested?.Invoke(), out card.Get);
            return card;
        }

        Text Words(Transform parent, string name, Color color, TextAnchor anchor)
        {
            Text text = ShopUi.Words(parent, name, font, color, anchor);
            ShopUi.ShrinkToFit(text);
            return text;
        }

        Button Press(Transform parent, string name, Color face, Color words, string key, UnityEngine.Events.UnityAction pressed, out Text label)
        {
            Image image = ShopUi.Picture(parent, name, square, face);
            Button button = ShopUi.Press(image, pressed);
            label = ShopUi.Words(image.transform, "Label", font, words, TextAnchor.MiddleCenter, Strings.Get(key));
            return button;
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = null;
            Refresh();
        }

        // Cards change height with what they show, so everything is placed again; it happens on a tap, never per frame.
        void Refresh()
        {
            if (!IsOpen || list == null) return;
            list.Refresh();
            var shown = new LevelCard[cards.Length];
            var needs = new bool[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                shown[i] = list.Card(i);
                needs[i] = shown[i].Open && shown[i].Needs.Count > 0;
            }
            layout = new LevelsLayout(laidOut.x, laidOut.y, needs);
            PlaceHeader();
            for (int i = 0; i < cards.Length; i++) Show(cards[i], shown[i], needs[i]);
        }

        void PlaceHeader()
        {
            float unit = layout.Unit;
            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box icon = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, icon.W / BackIconUnits, icon.X + icon.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - icon.Y - icon.H / 2f);
            ShopUi.Place(title, layout.Title, LevelsLayout.TitleFont * unit);
            Box box = layout.Balance;
            ShopUi.Place(balance, box, LevelsLayout.BalanceFont * unit);
            balance.text = MoneyText.Of(save.Money);
            float x = box.Right - balance.preferredWidth - (LevelsLayout.BillGap + BalanceBillWidth / 2f) * unit;
            ShopUi.Fit(balanceBill, BalanceBillWidth / BillArtWidth * unit, x - laidOut.x / 2f, laidOut.y / 2f - (box.Y + box.H / 2f));
        }

        void Show(Card card, LevelCard level, bool needs)
        {
            int i = card.Index;
            float unit = layout.Unit;
            Box box = layout.Card(i);
            ShopUi.Place(card.Root, box);
            card.Group.alpha = level.Open ? 1f : LockedAlpha;
            card.Border.gameObject.SetActive(needs);
            float border = needs ? layout.Border : 0f;
            ShopUi.Place(card.Border.rectTransform, new Box(0f, 0f, box.W, box.H));
            ShopUi.Place(card.Frame.rectTransform, new Box(border, border, box.W - 2f * border, box.H - 2f * border));
            ShopUi.Place(card.Name, layout.Name(i), LevelsLayout.NameFont * unit);
            ShopUi.Place(card.Line, layout.Line(i), LevelsLayout.LineFont * unit);
            card.Line.text = LineOf(level);

            for (int r = 0; r < card.Rewards.Length; r++)
            {
                bool shown = level.Open && r < level.StillOpen.Count;
                card.Rewards[r].Root.gameObject.SetActive(shown);
                if (shown) ShowReward(card.Rewards[r], level.StillOpen[r], layout.Reward(i, r));
            }
            for (int n = 0; n < card.Needs.Length; n++)
            {
                bool shown = needs && n < level.Needs.Count;
                card.Needs[n].Frame.gameObject.SetActive(shown);
                if (shown) ShowNeed(card.Needs[n], level.Needs[n], layout.Need(n));
            }

            bool lacking = needs && level.MissingPrice > 0;
            // Too poor to buy it, and money can be bought: the three buttons share the row.
            bool getting = lacking && !level.CanBuy && MoneyOnSale != null && MoneyOnSale();
            card.PlayButton.gameObject.SetActive(level.Playable);
            card.BuyButton.gameObject.SetActive(lacking);
            card.EarnButton.gameObject.SetActive(lacking);
            card.GetButton.gameObject.SetActive(getting);
            if (level.Playable) PlaceButton(card.PlayButton, card.Play, layout.Play(i));
            if (!lacking) return;
            PlaceButton(card.EarnButton, card.Earn, getting ? layout.EarnShort : layout.Earn);
            if (getting) PlaceButton(card.GetButton, card.Get, layout.GetMoney);
            card.BuyButton.interactable = level.CanBuy;
            card.BuyButton.targetGraphic.color = level.CanBuy ? view.button : view.wall;
            PlacePrice(card, level.MissingPrice, getting ? layout.BuyShort : layout.Buy);
        }

        string LineOf(LevelCard level)
        {
            if (!level.Open) return Strings.Get(Strings.Key.LevelLocked, level.Number - 1);
            if (level.Needs.Count > 0) return Strings.Get(Strings.Key.LevelNeedsItems);
            if (!level.HidesThing) return Strings.Get(Strings.Key.LevelNoItems);
            return Strings.Get(Strings.Key.LevelThing, Roster.Name(save.Help.Room), ThingCatalogue.Name(save.Help.Thing));
        }

        void ShowReward(Reward view, RewardLine line, Box box)
        {
            float unit = layout.Unit;
            ShopUi.Place(view.Root, box);
            view.Icon.sprite = line.Kind == RewardKind.Unseen ? art.ui_eye : line.Kind == RewardKind.Hearts ? heart : art.ui_clock;
            view.Icon.color = line.Kind == RewardKind.Hearts ? config.view.lifeLeft : Color.white;
            float icon = LevelsLayout.RewardIconPixels * unit;
            ShopUi.Place(view.Icon.rectTransform, new Box(0f, (box.H - icon) / 2f, icon, icon));
            view.Amount.text = MoneyText.Of(line.Amount);
            float left = icon + LevelsLayout.BillGap * unit;
            ShopUi.Place(view.Amount, new Box(left, 0f, box.W - left, box.H), LevelsLayout.RewardFont * unit);
        }

        void ShowNeed(Need shown, LevelNeed need, Box box)
        {
            float font = LevelsLayout.NeedFont * layout.Unit;
            ShopUi.Place(shown.Frame.rectTransform, box);
            shown.Icon.sprite = art.Of(need.Item);
            ShopUi.Place(shown.Icon.rectTransform, layout.NeedIcon);
            shown.Name.text = Strings.Get(Strings.Key.NeedCount, need.Count, Strings.Get(KitCatalogue.Of(need.Item).NameKey).ToLowerInvariant());
            ShopUi.Place(shown.Name, layout.NeedName, font);
            shown.Owned.text = Strings.Get(Strings.Key.YouHave, need.Owned);
            shown.Owned.color = need.Met ? view.button : view.prison.loss;
            ShopUi.Place(shown.Owned, layout.NeedOwned, font);
        }

        void PlaceButton(Button button, Text label, Box box)
        {
            float font = LevelsLayout.ButtonFont * layout.Unit;
            ShopUi.Place((RectTransform)button.transform, box);
            ShopUi.Place(label.rectTransform, new Box(0f, 0f, box.W, box.H));
            ShopUi.FitLine(label, font, font / 2f);
        }

        // "Buy for", the bill and the price stand together in the middle of the button.
        void PlacePrice(Card card, int price, Box box)
        {
            float unit = layout.Unit;
            PlaceButton(card.BuyButton, card.Buy, box);
            card.Price.text = MoneyText.Of(price);
            card.Buy.color = card.Price.color = card.BuyButton.interactable ? view.buttonText : view.shop.muted;
            card.Price.fontSize = card.Buy.fontSize;
            card.Price.resizeTextForBestFit = false;
            card.Price.horizontalOverflow = HorizontalWrapMode.Overflow;
            float gap = LevelsLayout.BillGap * unit;
            float bill = LevelsLayout.BillWidth * unit * 1.5f;
            float words = card.Buy.preferredWidth;
            float left = (box.W - words - bill - card.Price.preferredWidth - 2f * gap) / 2f;
            ShopUi.Place(card.Buy.rectTransform, new Box(left, 0f, words, box.H));
            ShopUi.Fit(card.Bill, bill / BillArtWidth, left + words + gap + bill / 2f - box.W / 2f, 0f);
            ShopUi.Place(card.Price.rectTransform, new Box(left + words + 2f * gap + bill, 0f, card.Price.preferredWidth, box.H));
        }
    }
}
