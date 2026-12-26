using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // What a won level paid, listed row by row over the cheering prisoner; like the kit screen it builds its own children.
    public sealed class EscapedScreen : MonoBehaviour
    {
        // Heights and widths of the pictures are the art's own units.
        const float BillArtWidth = 38f;
        const float BillArtHeight = 24f;
        // The header bill and the gaps are the concept's pixels.
        const float BalanceBillWidth = 82f;
        const float BillGap = 14f;
        const float SpotAlpha = 0.45f;

        static readonly int MaxRows = Enum.GetValues(typeof(RewardKind)).Length;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] Sprite square;
        [SerializeField] Font font;
        [SerializeField] Sprite heart;

        sealed class Row
        {
            public Image Frame, Icon;
            public Text Label, Amount;
        }

        ViewConfig view;
        EscapedLayout layout;
        RectTransform content;
        Vector2 laidOut;
        int levelNumber;
        Look look = Look.Default;
        LevelReward shown;
        string alsoShown;
        int rowCount;
        Row[] rows = new Row[0];
        FigurePicture figure;
        Image header, balanceBill, totalBill, stage, grass, gate, opening, moon, spot, spotCore;
        Text title, balance, heading, nothing, totalLabel, totalAmount, also;

        public event Action BackRequested;

        public bool IsOpen => gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public string TitleText => title.text;
        public string BalanceText => balance.text;
        public string TotalText => totalLabel.gameObject.activeSelf ? totalLabel.text + " " + totalAmount.text : "";
        public string NothingText => nothing.gameObject.activeSelf ? nothing.text : "";
        public string AlsoText => also.gameObject.activeSelf ? also.text : "";
        public int RowCount => rowCount;

        public string RowText(int i) => rows[i].Label.text;
        public string RowAmount(int i) => rows[i].Amount.text;

        public void Bind(int levelNumber)
        {
            this.levelNumber = levelNumber;
            view = config.view;
            ViewUtil.DiscardChildren(transform);
            shown = null;
            rowCount = 0;
            Build();
        }

        public void ShowLevel(int number)
        {
            levelNumber = number;
            title.text = Strings.Get(Strings.Key.LevelEscaped, number);
        }

        public void Wear(Look look)
        {
            this.look = look;
            if (figure != null) figure.Show(art.prisoner.Dress(look), Facing4.Front, ClipLibrary.Cheer);
        }

        public void ShowMoney(int amount)
        {
            if (balance == null) return;
            balance.text = MoneyText.Of(amount);
            PlaceBalanceBill();
        }

        // A null reward reads as an empty one; the extra line is for something that is not money, or null.
        public void Show(LevelReward reward, string alsoWords = null)
        {
            shown = reward;
            alsoShown = alsoWords;
            gameObject.SetActive(true);
            Relayout();
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (content.rect.size != laidOut) Relayout();
        }

        void Build()
        {
            Image background = ShopUi.Picture(transform, "Background", square, view.background);
            ShopUi.Stretch(background.rectTransform);
            // Swallows every touch the screen itself does not use, so none reaches the level behind.
            background.raycastTarget = true;
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, view.topBar);
            title = Words(content, "Title", view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.LevelEscaped, levelNumber));
            ShopUi.ShrinkToFit(title);
            balance = Words(content, "Balance", view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            stage = ShopUi.Picture(content, "Stage", square, view.kit.stage);
            grass = ShopUi.Picture(content, "Grass", square, view.kit.grass);
            gate = ShopUi.Picture(content, "Gate", square, view.kit.gate);
            opening = ShopUi.Picture(content, "Opening", square, view.kit.gateOpen);
            moon = ShopUi.Picture(content, "Moon", art.ui_disc, view.kit.moon);
            spot = ShopUi.Picture(content, "Spot", art.ui_disc, WithAlpha(view.player, SpotAlpha));
            spotCore = ShopUi.Picture(content, "SpotCore", art.ui_disc, view.background);
            figure = new FigurePicture(content, "Figure", view.anim);
            Wear(look);

            heading = Words(content, "Heading", view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.YourRewards));
            rows = new Row[MaxRows];
            for (int i = 0; i < rows.Length; i++) rows[i] = BuildRow(i);
            totalLabel = Words(content, "TotalLabel", view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.RewardTotal));
            totalAmount = Words(content, "TotalAmount", view.kit.money, TextAnchor.MiddleRight);
            totalBill = ShopUi.Picture(content, "TotalBill", art.ui_bill, Color.white);
            nothing = Words(content, "Nothing", view.shop.muted, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.RewardNothing));
            ShopUi.ShrinkToFit(nothing);
            also = Words(content, "Also", view.text, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(also);

            BackButton = BuildButton("Back", view.button, view.buttonText, Strings.Get(Strings.Key.BackToPrison), () => BackRequested?.Invoke(), EscapedLayout.BackFont);
        }

        Row BuildRow(int index)
        {
            var row = new Row { Frame = ShopUi.Picture(content, "Row" + index, square, view.wallFront) };
            Transform root = row.Frame.transform;
            row.Icon = ShopUi.Picture(root, "Icon", null, Color.white);
            row.Label = Words(root, "Text", view.text, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(row.Label);
            row.Amount = Words(root, "Amount", view.kit.money, TextAnchor.MiddleRight);
            return row;
        }

        Button BuildButton(string name, Color face, Color textColor, string words, UnityEngine.Events.UnityAction pressed, float fontSize)
        {
            Image image = ShopUi.Picture(content, name, square, face);
            Button button = ShopUi.Press(image, pressed);
            Text label = Words(image.transform, "Label", textColor, TextAnchor.MiddleCenter, words);
            ShopUi.Stretch(label.rectTransform);
            ShopUi.ShrinkToFit(label);
            label.resizeTextMaxSize = Mathf.RoundToInt(fontSize);
            return button;
        }

        Text Words(Transform parent, string name, Color color, TextAnchor anchor, string text = "")
        {
            Text made = ShopUi.Label(parent, name, font, color, anchor);
            made.text = text;
            return made;
        }

        static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = new EscapedLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            ShopUi.Place(title, layout.Title, EscapedLayout.TitleFont * unit);
            ShopUi.Place(balance, layout.Balance, EscapedLayout.BalanceFont * unit);

            ShopUi.Place(stage.rectTransform, layout.Stage);
            ShopUi.Place(grass.rectTransform, layout.Grass);
            ShopUi.Place(gate.rectTransform, layout.Gate);
            ShopUi.Place(opening.rectTransform, layout.Opening);
            ShopUi.Place(moon.rectTransform, layout.Moon);
            ShopUi.Place(spot.rectTransform, layout.Spot);
            ShopUi.Place(spotCore.rectTransform, layout.SpotCore);
            Box feet = layout.FigureFeet;
            figure.Root.anchorMin = figure.Root.anchorMax = figure.Root.pivot = new Vector2(0f, 1f);
            figure.Root.anchoredPosition = new Vector2(feet.X, -feet.Y);
            figure.Resize(layout.FigureUnit);

            ShopUi.Place(heading, layout.Heading, EscapedLayout.HeadingFont * unit);
            ShopUi.Place(nothing, layout.Nothing, EscapedLayout.NothingFont * unit);
            PlaceButton(BackButton, layout.Back, EscapedLayout.BackFont);
            Refresh();
        }

        void PlaceButton(Button button, Box box, float fontSize)
        {
            ShopUi.Place((RectTransform)button.transform, box);
            Text label = button.GetComponentInChildren<Text>();
            label.fontSize = label.resizeTextMaxSize = Mathf.RoundToInt(fontSize * layout.Unit);
            label.resizeTextMinSize = label.fontSize / 2;
        }

        void Refresh()
        {
            float unit = layout.Unit;
            bool any = shown != null && shown.Lines.Count > 0;
            rowCount = any ? Math.Min(shown.Lines.Count, rows.Length) : 0;
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                row.Frame.gameObject.SetActive(i < rowCount);
                if (i >= rowCount) continue;
                RewardLine line = shown.Lines[i];
                ShopUi.Place(row.Frame.rectTransform, layout.Row(i));
                ShopUi.Place(row.Label, layout.RowText, EscapedLayout.RowFont * unit);
                ShopUi.Place(row.Amount, layout.RowAmount, EscapedLayout.AmountFont * unit);
                row.Label.text = line.Text;
                row.Amount.text = MoneyText.Gain(line.Amount);
                PlaceIcon(row, line.Kind, layout.Row(i));
            }

            totalLabel.gameObject.SetActive(any);
            totalAmount.gameObject.SetActive(any);
            totalBill.gameObject.SetActive(any);
            if (any)
            {
                Box total = layout.Total(rowCount);
                ShopUi.Place(totalLabel, InColumn(total, layout.TotalLabel), EscapedLayout.TotalFont * unit);
                ShopUi.Place(totalAmount, InColumn(total, layout.TotalAmount), EscapedLayout.TotalFont * unit);
                totalAmount.text = MoneyText.Gain(shown.Total);
                float billScale = EscapedLayout.TotalBillHeight / BillArtHeight * unit;
                Box amount = InColumn(total, layout.TotalAmount);
                float centreX = amount.Right - totalAmount.preferredWidth - (BillGap * unit + BillArtWidth * billScale / 2f);
                PlaceBill(totalBill, billScale, centreX, amount.Y + amount.H / 2f);
            }
            nothing.gameObject.SetActive(!any);
            bool extra = !string.IsNullOrEmpty(alsoShown);
            also.gameObject.SetActive(extra);
            if (extra)
            {
                also.text = alsoShown;
                ShopUi.Place(also, layout.Also(rowCount), EscapedLayout.RowFont * unit);
            }
            PlaceBalanceBill();
        }

        void PlaceIcon(Row row, RewardKind kind, Box rowBox)
        {
            Box icon = layout.RowIcon;
            if (kind == RewardKind.Hearts)
            {
                row.Icon.sprite = heart;
                row.Icon.color = view.lifeLeft;
                ShopUi.Place(row.Icon.rectTransform, layout.RowHeart);
                return;
            }
            row.Icon.sprite = SpriteOf(kind);
            row.Icon.color = Color.white;
            float scale = icon.W / EscapedLayout.IconArtUnits;
            ShopUi.Fit(row.Icon, scale, icon.X + icon.W / 2f - rowBox.W / 2f, rowBox.H / 2f - icon.Y - icon.H / 2f);
        }

        Sprite SpriteOf(RewardKind kind)
        {
            switch (kind)
            {
                case RewardKind.Unseen: return art.ui_eye;
                case RewardKind.Fast: return art.ui_clock;
                case RewardKind.Envelope: return art.ui_envelope;
                default: return art.ui_bill;
            }
        }

        void PlaceBalanceBill()
        {
            if (layout == null) return;
            float unit = layout.Unit;
            Box box = layout.Balance;
            float scale = BalanceBillWidth / BillArtWidth * unit;
            PlaceBill(balanceBill, scale, box.Right - balance.preferredWidth - (BillGap * unit + BalanceBillWidth * unit / 2f), box.Y + box.H / 2f);
        }

        // Boxes of the row's pieces are measured from the row's corner; a total has no frame, so its pieces go straight on the screen.
        static Box InColumn(Box row, Box part) => new Box(row.X + part.X, row.Y + part.Y, part.W, part.H);

        // The point is the bill's middle, from the screen's top left.
        void PlaceBill(Image bill, float scale, float x, float y)
        {
            Rect parent = ((RectTransform)bill.transform.parent).rect;
            ShopUi.Fit(bill, scale, x - parent.width / 2f, parent.height / 2f - y);
        }
    }
}
