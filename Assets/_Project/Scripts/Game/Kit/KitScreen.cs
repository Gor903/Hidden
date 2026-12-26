using System;
using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // Draws the kit model and hands taps to it; like the shop it builds its own children.
    public sealed class KitScreen : MonoBehaviour
    {
        const float BackIconUnits = 24f;
        const float ItemUnits = 48f;
        const float BillUnits = 38f;
        // Bill widths and gaps are the concept's pixels.
        const float BalanceBillWidth = 82f;
        const float PriceBillWidth = 63f;
        const float ButtonBillWidth = 88f;
        const float BillGap = 14f;
        const float ButtonBillGap = 24f;
        const float InfoLineSpacing = 1.15f;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        sealed class Card
        {
            public KitItemDef Def;
            public Image Frame, Face, Icon, Bill, Tag;
            public Text Name, Price, Taken, TagLabel;
            public Button Button;
        }

        sealed class Chip
        {
            public Image Face;
            public Text Label;
        }

        KitModel kit;
        ViewConfig view;
        KitScreenLayout layout;
        RectTransform content;
        Vector2 laidOut;
        int openedFrame;
        Card[] cards = new Card[0];
        readonly List<Chip> chips = new List<Chip>();
        Image header, backIcon, balanceBill, buyBill, plusFace, plusAcross, plusUp;
        Text title, balance, heading, sub, itemName, info, choiceLabel, buyLabel, buyPrice;

        public event Action Closed;
        // The way to the shop's money tab; the screen is hidden, not closed, so whoever listens brings it back.
        public event Action MoneyRequested;

        // Set by the game: false or unset hides the plus, so a build without a store has no dead end.
        public Func<bool> MoneyOnSale { get; set; }

        public bool IsOpen => gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public Button BuyButton { get; private set; }
        public Button ChoiceButton { get; private set; }
        public Button PlusButton { get; private set; }
        public string BalanceText => balance.text;
        public string BuyText => (buyLabel.text + " " + buyPrice.text).TrimEnd();
        public string ChoiceText => ChoiceButton.gameObject.activeSelf ? choiceLabel.text : "";

        public Button CardButton(KitItem item) => cards[(int)item].Button;
        public string PriceText(KitItem item) => cards[(int)item].Price.text;
        public string TagText(KitItem item) => cards[(int)item].Tag.gameObject.activeSelf ? cards[(int)item].TagLabel.text : "";
        public string TakenText(KitItem item) => cards[(int)item].Taken.text;

        public void Bind(KitModel model)
        {
            if (kit != null) kit.Changed -= Refresh;
            ViewUtil.DiscardChildren(transform);
            chips.Clear();
            kit = model;
            view = config.view;
            Build();
            kit.Changed += Refresh;
        }

        void OnDestroy()
        {
            if (kit != null) kit.Changed -= Refresh;
        }

        public void Open()
        {
            openedFrame = Time.frameCount;
            gameObject.SetActive(true);
            Relayout();
        }

        public void Hide() => gameObject.SetActive(false);

        public void Close()
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Update()
        {
            // The press that closed the shop over this screen must not close it too.
            if (Time.frameCount != openedFrame && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (content.rect.size != laidOut) Relayout();
        }

        void Build()
        {
            Image background = ShopUi.Picture(transform, "Background", square, view.background);
            ShopUi.Stretch(background.rectTransform);
            // Swallows every touch the screen itself does not use, so none reaches the panel behind.
            background.raycastTarget = true;
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, view.topBar);
            Image back = ShopUi.Picture(content, "Back", square, Color.clear);
            BackButton = ShopUi.Press(back, Close);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            title = Words(content, "Title", view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.EscapeKit));
            balance = Words(content, "Balance", view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);
            Image plus = ShopUi.Picture(content, "Plus", square, Color.clear);
            PlusButton = ShopUi.Press(plus, () => MoneyRequested?.Invoke());
            plusFace = ShopUi.Picture(plus.transform, "Face", square, view.button);
            plusAcross = ShopUi.Picture(plusFace.transform, "Across", square, view.buttonText);
            plusUp = ShopUi.Picture(plusFace.transform, "Up", square, view.buttonText);
            heading = Words(content, "Heading", view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.KitTitle));
            sub = Words(content, "Sub", view.shop.muted, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.KitSub, kit.KindsPerLevel));

            cards = new Card[KitCatalogue.All.Count];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(KitCatalogue.All[i]);

            itemName = Words(content, "ItemName", view.text, TextAnchor.MiddleLeft);
            info = Words(content, "Info", view.shop.muted, TextAnchor.UpperLeft);
            ShopUi.ShrinkToFit(info);
            info.lineSpacing = InfoLineSpacing;

            Image choice = ShopUi.Picture(content, "Choice", square, view.wall);
            ChoiceButton = ShopUi.Press(choice, kit.PressChoice);
            choiceLabel = Words(choice.transform, "Label", view.text, TextAnchor.MiddleCenter);
            ShopUi.Stretch(choiceLabel.rectTransform);
            Image buy = ShopUi.Picture(content, "Buy", square, view.button);
            BuyButton = ShopUi.Press(buy, kit.Press);
            buyLabel = Words(buy.transform, "Label", view.buttonText, TextAnchor.MiddleCenter);
            buyPrice = Words(buy.transform, "Price", view.buttonText, TextAnchor.MiddleLeft);
            buyBill = ShopUi.Picture(buy.transform, "Bill", art.ui_bill, Color.white);
        }

        Card BuildCard(KitItemDef def)
        {
            var card = new Card { Def = def, Frame = ShopUi.Picture(content, def.Id, square, view.wallFront) };
            Transform root = card.Frame.transform;
            card.Button = ShopUi.Press(card.Frame, () => kit.Tap(def.Item));
            card.Face = ShopUi.Picture(root, "Face", square, view.wallFront);
            card.Icon = ShopUi.Picture(root, "Icon", art.Of(def.Item), Color.white);
            card.Name = Words(root, "Name", view.text, TextAnchor.MiddleCenter, Strings.Get(def.NameKey));
            ShopUi.ShrinkToFit(card.Name);
            card.Price = Words(root, "Price", view.kit.money, TextAnchor.MiddleCenter, MoneyText.Of(kit.Price(def.Item)));
            card.Bill = ShopUi.Picture(root, "Bill", art.ui_bill, Color.white);
            card.Taken = Words(root, "Taken", view.button, TextAnchor.MiddleCenter);
            card.Tag = ShopUi.Picture(root, "Tag", square, view.button);
            card.TagLabel = Words(card.Tag.transform, "Label", view.buttonText, TextAnchor.MiddleCenter);
            ShopUi.Stretch(card.TagLabel.rectTransform);
            return card;
        }

        Text Words(Transform parent, string name, Color color, TextAnchor anchor, string text = "")
        {
            Text made = ShopUi.Label(parent, name, font, color, anchor);
            made.text = text;
            return made;
        }

        void Refresh()
        {
            if (!IsOpen || layout == null) return;
            float unit = layout.Unit;
            balance.text = MoneyText.Of(kit.Money);
            PlaceBill(balanceBill, BalanceBillWidth, layout.Balance.Right - balance.preferredWidth - (BillGap + BalanceBillWidth / 2f) * unit,
                layout.Balance.Y + layout.Balance.H / 2f);

            foreach (Card card in cards)
            {
                int owned = kit.Owned(card.Def.Item);
                int taking = kit.Taking(card.Def.Item);
                card.Frame.color = kit.Selected == card.Def ? view.button : view.wallFront;
                card.Tag.gameObject.SetActive(owned > 0);
                card.TagLabel.text = Strings.Get(Strings.Key.YouHave, owned);
                ShopUi.Place(card.Tag.rectTransform, layout.CardTag(card.TagLabel.preferredWidth));
                card.Taken.text = taking > 0 ? Strings.Get(Strings.Key.InPockets, taking) : "";
            }

            itemName.text = Strings.Get(kit.Selected.NameKey);
            info.text = kit.Info;
            ShowChips();
            ShowChoice();
            ShowBuy();
        }

        void ShowChips()
        {
            IReadOnlyList<string> words = kit.Chips;
            float x = 0f;
            for (int i = 0; i < Math.Max(words.Count, chips.Count); i++)
            {
                if (i == chips.Count) chips.Add(NewChip(i));
                Chip chip = chips[i];
                chip.Face.gameObject.SetActive(i < words.Count);
                if (i >= words.Count) continue;
                chip.Label.fontSize = Mathf.RoundToInt(KitScreenLayout.ChipFont * layout.Unit);
                chip.Label.text = words[i];
                Box box = layout.Chip(x, chip.Label.preferredWidth);
                ShopUi.Place(chip.Face.rectTransform, box);
                x += box.W + KitScreenLayout.ChipGap * layout.Unit;
            }
        }

        Chip NewChip(int index)
        {
            var chip = new Chip { Face = ShopUi.Picture(content, "Chip" + index, square, view.wallFront) };
            chip.Label = Words(chip.Face.transform, "Label", view.text, TextAnchor.MiddleCenter);
            ShopUi.Stretch(chip.Label.rectTransform);
            return chip;
        }

        void ShowChoice()
        {
            KitChoice choice = kit.Choice;
            bool full = choice == KitChoice.NoRoom;
            ChoiceButton.gameObject.SetActive(choice != KitChoice.Hidden);
            ChoiceButton.interactable = !full;
            ChoiceButton.targetGraphic.color = full ? view.wallFront : view.wall;
            choiceLabel.color = full ? view.shop.muted : view.text;
            if (full) choiceLabel.text = Strings.Get(Strings.Key.KindsFull, kit.KindsPerLevel);
            else choiceLabel.text = Strings.Get(choice == KitChoice.Leave ? Strings.Key.LeaveBehind : Strings.Key.TakeAlong);
        }

        void ShowBuy()
        {
            KitButton button = kit.Button;
            bool canBuy = button == KitButton.Buy;
            bool priced = canBuy || button == KitButton.TooDear;
            BuyButton.interactable = canBuy;
            BuyButton.targetGraphic.color = canBuy ? view.button : view.wallFront;
            buyLabel.color = buyPrice.color = canBuy ? view.buttonText : view.shop.muted;
            buyLabel.text = Strings.Get(priced ? Strings.Key.BuyForMoney : Strings.Key.HaveMost);
            buyPrice.text = priced ? MoneyText.Of(kit.Price(kit.Selected.Item)) : "";

            // The words, the bill and the price stand in a row that is centred as a whole.
            float unit = layout.Unit;
            float font = KitScreenLayout.ButtonFont * unit;
            Box box = layout.Button;
            ShopUi.Place(buyLabel, new Box(0f, 0f, box.W, box.H), font);
            ShopUi.Place(buyPrice, new Box(0f, 0f, box.W, box.H), font);
            buyBill.enabled = priced;
            if (!priced) return;
            float gap = ButtonBillGap * unit;
            float bill = ButtonBillWidth * unit;
            float left = (box.W - buyLabel.preferredWidth - buyPrice.preferredWidth - bill - 2f * gap) / 2f;
            float billX = left + buyLabel.preferredWidth + gap;
            buyLabel.rectTransform.anchoredPosition = new Vector2(left + (buyLabel.preferredWidth - box.W) / 2f, 0f);
            buyPrice.rectTransform.anchoredPosition = new Vector2(billX + bill + gap, 0f);
            PlaceBill(buyBill, ButtonBillWidth, billX + bill / 2f, box.H / 2f);
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            bool plus = MoneyOnSale != null && MoneyOnSale();
            layout = new KitScreenLayout(laidOut.x, laidOut.y, plus);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box back = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, back.W / BackIconUnits, back.X + back.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - back.Y - back.H / 2f);
            ShopUi.Place(title, layout.Title, KitScreenLayout.TitleFont * unit);
            ShopUi.Place(balance, layout.Balance, KitScreenLayout.BalanceFont * unit);
            PlacePlus(plus);
            ShopUi.Place(heading, layout.Heading, KitScreenLayout.HeadingFont * unit);
            ShopUi.Place(sub, layout.Sub, KitScreenLayout.SubFont * unit);
            for (int i = 0; i < cards.Length; i++) PlaceCard(cards[i], layout.Card(i));
            ShopUi.Place(itemName, layout.Name, KitScreenLayout.NameFont * unit);
            ShopUi.Place(info, layout.InfoText, KitScreenLayout.InfoFont * unit);
            ShopUi.Place((RectTransform)ChoiceButton.transform, layout.Choice);
            choiceLabel.fontSize = Mathf.RoundToInt(KitScreenLayout.ChoiceFont * unit);
            ShopUi.Place((RectTransform)BuyButton.transform, layout.Button);
            Refresh();
        }

        void PlacePlus(bool shown)
        {
            PlusButton.gameObject.SetActive(shown);
            if (!shown) return;
            Box tap = layout.PlusTap;
            Box face = layout.Plus;
            ShopUi.Place((RectTransform)PlusButton.transform, tap);
            ShopUi.Place(plusFace.rectTransform, new Box(face.X - tap.X, face.Y - tap.Y, face.W, face.H));
            Box across = layout.PlusAcross;
            Box up = layout.PlusUp;
            ShopUi.Place(plusAcross.rectTransform, new Box(across.X - face.X, across.Y - face.Y, across.W, across.H));
            ShopUi.Place(plusUp.rectTransform, new Box(up.X - face.X, up.Y - face.Y, up.W, up.H));
        }

        void PlaceCard(Card card, Box box)
        {
            float unit = layout.Unit;
            float border = KitScreenLayout.CardBorder * unit;
            ShopUi.Place(card.Frame.rectTransform, box);
            ShopUi.Place(card.Face.rectTransform, new Box(border, border, box.W - 2f * border, box.H - 2f * border));
            Box picture = layout.CardPicture;
            ShopUi.Fit(card.Icon, picture.W / ItemUnits, 0f, box.H / 2f - picture.Y - picture.H / 2f);
            ShopUi.Place(card.Name, layout.CardName, KitScreenLayout.CardNameFont * unit);
            ShopUi.Place(card.Taken, layout.CardTaken, KitScreenLayout.TagFont * unit);
            card.TagLabel.fontSize = Mathf.RoundToInt(KitScreenLayout.TagFont * unit);

            float extra = (PriceBillWidth + BillGap) * unit;
            Box price = layout.CardPrice;
            ShopUi.Place(card.Price, new Box(price.X + extra / 2f, price.Y, price.W, price.H),
                KitScreenLayout.CardPriceFont * unit);
            PlaceBill(card.Bill, PriceBillWidth, box.W / 2f - (card.Price.preferredWidth + BillGap * unit) / 2f, price.Y + price.H / 2f);
        }

        // The point is the bill's middle, from the parent's top left.
        void PlaceBill(Image bill, float width, float x, float y)
        {
            Rect parent = ((RectTransform)bill.transform.parent).rect;
            ShopUi.Fit(bill, width / BillUnits * layout.Unit, x - parent.width / 2f, parent.height / 2f - y);
        }
    }
}
