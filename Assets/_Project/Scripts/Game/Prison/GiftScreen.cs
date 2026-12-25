using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The daily gift: his cell with the envelope, seven cards and one button; like the jobs list it builds its own children and decides nothing.
    public sealed class GiftScreen : MonoBehaviour
    {
        const float BackIconUnits = 24f;
        // Bill widths and gaps are the concept's pixels.
        const float BalanceBillWidth = 82f;
        const float BillGap = 14f;
        const float BillArtWidth = 38f;
        const float BillArtHeight = 24f;
        // A word's measured width is exact, so a hair more keeps it from shrinking for rounding.
        const float WordSlack = 2f;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] PrisonArtSet prisonArt;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        sealed class Card
        {
            public Image Frame, Inside;
            public Text Name, Worth;
        }

        PlayerSave save;
        ViewConfig view;
        GiftLayout layout;
        RectTransform content;
        Vector2 laidOut;
        Card[] cards = new Card[0];
        Look look = Look.Default;
        FigurePicture figure;
        Image header, backIcon, balanceBill, wall, skirting, floor, window, sheet, blanket, spot, footShadow, envelope, takeFace, takeBill, connect, connectDot;
        Image[] legs = new Image[2];
        Text title, balance, headline, sub, takeLabel, takeAmount, connectText, note;
        // What the screen shows now; null until it has been drawn once after opening.
        GiftState? shown;
        int shownIndex;
        float okLeft;

        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public Button TakeButton { get; private set; }
        public string HeadlineText => headline.text;
        public string TakeText => takeLabel.text;
        public string BalanceText => balance.text;
        public bool ConnectShown => connect.gameObject.activeSelf;
        public bool EnvelopeShown => envelope.enabled;

        public string NameText(int i) => cards[i].Name.text;
        public string WorthText(int i) => cards[i].Worth.text;

        public void Bind(PlayerSave playerSave)
        {
            if (save != null) save.Changed -= Refresh;
            ViewUtil.DiscardChildren(transform);
            save = playerSave;
            view = config.view;
            shown = null;
            Build();
            save.Changed += Refresh;
        }

        // Before Bind it only stores the look, which the figure then wears.
        public void Wear(Look worn)
        {
            look = worn;
            ShowFigure();
        }

        void OnDestroy()
        {
            if (save != null) save.Changed -= Refresh;
        }

        public void Open()
        {
            shown = null;
            okLeft = 0f;
            ShowFigure();
            gameObject.SetActive(true);
            Relayout();
        }

        // Goes without telling anyone, for the home being closed under it.
        public void Hide() => gameObject.SetActive(false);

        public void Close()
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (content.rect.size != laidOut) Relayout();
            Step(Time.unscaledDeltaTime);
        }

        // Follows the save, then counts the delay of OK down.
        public void Step(float dt)
        {
            Follow();
            if (okLeft <= 0f) return;
            okLeft -= dt;
            if (okLeft <= 0f) TakeButton.interactable = true;
        }

        // The day can become known or change while the screen is open.
        public void Follow()
        {
            if (!IsOpen || layout == null) return;
            if (save.Gift != shown || save.GiftIndex != shownIndex) Refresh();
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
            BackButton = ShopUi.Press(back, Close);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.PrisonYourCell));
            ShopUi.ShrinkToFit(title);
            balance = ShopUi.Words(content, "Balance", font, view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            wall = ShopUi.Picture(content, "Wall", square, view.shop.stageWall);
            skirting = ShopUi.Picture(content, "Skirting", square, view.wallFront);
            floor = ShopUi.Picture(content, "Floor", square, view.shop.stageFloor);
            window = ShopUi.Picture(content, "Window", art.stage_window, Color.white);
            sheet = ShopUi.Picture(content, "Sheet", square, view.text);
            blanket = ShopUi.Picture(content, "Blanket", square, view.prison.giftBlanket);
            for (int i = 0; i < legs.Length; i++) legs[i] = ShopUi.Picture(content, "Leg" + i, square, view.prison.bars);
            spot = ShopUi.Picture(content, "Spot", art.ui_disc, view.shop.spot);
            footShadow = ShopUi.Picture(content, "FootShadow", art.ui_disc, view.shop.footShadow);
            figure = new FigurePicture(content, "Player", view.anim);
            envelope = ShopUi.Picture(content, "Envelope", prisonArt.sign_gift, Color.white);

            headline = Words("Headline", view.text, TextAnchor.MiddleLeft);
            sub = Words("Sub", view.shop.muted, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.GiftSub));
            cards = new Card[GiftLayout.Cards];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(i);

            takeFace = ShopUi.Picture(content, "Take", square, view.button);
            TakeButton = ShopUi.Press(takeFace, PressTake);
            takeLabel = ShopUi.Words(takeFace.transform, "TakeLabel", font, view.buttonText, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(takeLabel);
            takeBill = ShopUi.Picture(takeFace.transform, "TakeBill", art.ui_bill, Color.white);
            takeAmount = ShopUi.Words(takeFace.transform, "TakeAmount", font, view.buttonText, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(takeAmount);

            connect = ShopUi.Picture(content, "Connect", square, view.wallFront);
            connectDot = ShopUi.Picture(connect.transform, "Dot", art.ui_disc, view.prison.barFill);
            connectText = ShopUi.Words(connect.transform, "ConnectText", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.GiftConnect));
            ShopUi.ShrinkToFit(connectText);
            note = Words("Note", view.shop.muted, TextAnchor.UpperLeft, Strings.Get(Strings.Key.GiftClock));
            ShowFigure();
        }

        Text Words(string name, Color color, TextAnchor anchor, string words = "")
        {
            Text text = ShopUi.Words(content, name, font, color, anchor, words);
            ShopUi.ShrinkToFit(text);
            return text;
        }

        Card BuildCard(int i)
        {
            var card = new Card { Frame = ShopUi.Picture(content, "Card" + i, square, view.wallFront) };
            card.Inside = ShopUi.Picture(card.Frame.transform, "Inside", square, view.wallFront);
            card.Name = ShopUi.Words(card.Frame.transform, "Name", font, view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.GiftNumber, i + 1));
            ShopUi.ShrinkToFit(card.Name);
            card.Worth = ShopUi.Words(card.Frame.transform, "Worth", font, view.kit.money, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(card.Worth);
            return card;
        }

        // He holds the envelope out until it is taken, then the hand is nearly empty.
        void ShowFigure()
        {
            if (figure == null) return;
            float far = shown == GiftState.Taken ? GiftLayout.FarTurnEmpty : GiftLayout.FarTurn;
            figure.Show(art.prisoner.Dress(look), Facing4.Front, null, new FigurePicture.ArmTurns(GiftLayout.NearTurn, far));
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = new GiftLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box icon = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, icon.W / BackIconUnits, icon.X + icon.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - icon.Y - icon.H / 2f);
            ShopUi.Place(title, layout.Title, GiftLayout.TitleFont * unit);
            ShopUi.Place(balance, layout.Balance, GiftLayout.BalanceFont * unit);

            ShopUi.Place(wall.rectTransform, layout.Wall);
            ShopUi.Place(skirting.rectTransform, layout.Skirting);
            ShopUi.Place(floor.rectTransform, layout.Floor);
            PlaceAt(window, layout.Window, GiftLayout.WindowUnit * unit);
            ShopUi.Place(sheet.rectTransform, layout.Sheet);
            ShopUi.Place(blanket.rectTransform, layout.Blanket);
            for (int i = 0; i < legs.Length; i++) ShopUi.Place(legs[i].rectTransform, layout.BedLeg(i));
            ShopUi.Place(spot.rectTransform, layout.Spot);
            ShopUi.Place(footShadow.rectTransform, layout.FootShadow);
            Box feet = layout.Feet;
            figure.Root.anchorMin = figure.Root.anchorMax = figure.Root.pivot = new Vector2(0f, 1f);
            figure.Root.anchoredPosition = new Vector2(feet.X, -feet.Y);
            figure.Resize(GiftLayout.FigureUnit * unit);
            PlaceAt(envelope, layout.Envelope, GiftLayout.EnvelopeUnit * unit);
            envelope.rectTransform.localRotation = Quaternion.Euler(0f, 0f, GiftLayout.EnvelopeTurn);

            ShopUi.Place(headline, layout.Headline, GiftLayout.HeadlineFont * unit);
            ShopUi.Place(sub, layout.Sub, GiftLayout.SubFont * unit);
            for (int i = 0; i < cards.Length; i++) PlaceCard(cards[i], layout.Card(i));
            ShopUi.Place(connect.rectTransform, layout.Connect);
            ShopUi.Place(connectDot.rectTransform, layout.ConnectDot);
            ShopUi.Place(connectText, layout.ConnectText, GiftLayout.ConnectFont * unit);
            ShopUi.Place(note, layout.Note, GiftLayout.NoteFont * unit);
            Refresh();
        }

        // Puts a drawing's own pivot on a point of the layout, which is measured from the corner.
        void PlaceAt(Image image, Box point, float unit) => ShopUi.Fit(image, unit, point.X - laidOut.x / 2f, laidOut.y / 2f - point.Y);

        void PlaceCard(Card card, Box box)
        {
            float unit = layout.Unit;
            ShopUi.Place(card.Frame.rectTransform, box);
            ShopUi.Place(card.Inside.rectTransform, layout.CardInside);
            ShopUi.Place(card.Name, layout.CardName, GiftLayout.CardFont * unit);
            ShopUi.Place(card.Worth, layout.CardWorth, GiftLayout.CardFont * unit);
        }

        void PressTake()
        {
            if (shown == GiftState.Taken)
            {
                if (okLeft <= 0f) Close();
                return;
            }
            save.TakeGift();
            // A full wallet takes the gift without raising a change.
            Refresh();
        }

        void Refresh()
        {
            if (!IsOpen || layout == null) return;
            PrisonViewConfig prison = view.prison;
            GiftState state = save.Gift;
            int index = save.GiftIndex;
            if (shown == GiftState.Ready && state == GiftState.Taken) okLeft = prison.giftOkSeconds;
            bool figureChanges = (shown == GiftState.Taken) != (state == GiftState.Taken);
            shown = state;
            shownIndex = index;
            if (figureChanges) ShowFigure();

            balance.text = MoneyText.Of(save.Money);
            Box box = layout.Balance;
            Rect parent = ((RectTransform)balanceBill.transform.parent).rect;
            float x = box.Right - balance.preferredWidth - (BillGap + BalanceBillWidth / 2f) * layout.Unit;
            ShopUi.Fit(balanceBill, BalanceBillWidth / BillArtWidth * layout.Unit, x - parent.width / 2f, parent.height / 2f - (box.Y + box.H / 2f));

            bool taken = state == GiftState.Taken;
            headline.text = Strings.Get(taken ? Strings.Key.GiftTomorrow : Strings.Key.GiftTitle);
            envelope.enabled = !taken;
            connect.gameObject.SetActive(state == GiftState.NoDay);
            for (int i = 0; i < cards.Length; i++) ShowCard(cards[i], i, index, taken);
            ShowTake(state, index);
        }

        void ShowCard(Card card, int i, int index, bool taken)
        {
            PrisonViewConfig prison = view.prison;
            bool before = i < index;
            bool current = i == index;
            float alpha = before ? prison.giftDimAlpha : 1f;
            card.Frame.color = Faded(current ? view.button : view.wallFront, alpha);
            card.Inside.enabled = current;
            card.Name.color = Faded(view.text, alpha);
            bool done = before || current && taken;
            card.Worth.text = done ? Strings.Get(Strings.Key.GiftTaken) : MoneyText.Of(save.Economy.dailyGift[i]);
            card.Worth.color = Faded(done ? view.button : view.kit.money, alpha);
        }

        void ShowTake(GiftState state, int index)
        {
            float unit = layout.Unit;
            bool ready = state == GiftState.Ready;
            bool taken = state == GiftState.Taken;
            Color words = state == GiftState.NoDay ? view.shop.muted : view.buttonText;
            takeFace.color = state == GiftState.NoDay ? view.wall : view.button;
            TakeButton.interactable = ready || taken && okLeft <= 0f;
            takeLabel.text = Strings.Get(taken ? Strings.Key.Ok : Strings.Key.GiftTake);
            takeLabel.color = words;
            takeAmount.text = taken ? string.Empty : MoneyText.Of(save.Economy.dailyGift[index]);
            takeAmount.color = words;
            takeBill.enabled = !taken;
            takeBill.color = new Color(1f, 1f, 1f, state == GiftState.NoDay ? view.kit.unlitAlpha : 1f);

            Box face = layout.Take;
            ShopUi.Place(takeFace.rectTransform, face);
            var whole = new Box(0f, 0f, face.W, face.H);
            float font = GiftLayout.TakeFont * unit;
            ShopUi.Place(takeLabel, whole, font);
            if (taken) return;

            // The word, the bill and the amount stand in one row, centred together.
            ShopUi.Place(takeAmount, whole, font);
            float labelWidth = takeLabel.preferredWidth + WordSlack;
            float amountWidth = takeAmount.preferredWidth + WordSlack;
            float billHeight = GiftLayout.TakeBillHeight * unit;
            float billWidth = billHeight * BillArtWidth / BillArtHeight;
            float gap = GiftLayout.TakeGap * unit;
            float left = (face.W - (labelWidth + gap + billWidth + gap + amountWidth)) / 2f;
            ShopUi.Place(takeLabel, new Box(left, 0f, labelWidth, face.H), font);
            float billX = left + labelWidth + gap;
            ShopUi.Fit(takeBill, billHeight / BillArtHeight, billX + billWidth / 2f - face.W / 2f, 0f);
            ShopUi.Place(takeAmount, new Box(billX + billWidth + gap, 0f, amountWidth, face.H), font);
        }

        static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);
    }
}
