using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // What the three prisoner screens share: the header, his cell with him in it and what he says; each builds its own pieces and decides nothing.
    public abstract class TalkScreen : MonoBehaviour
    {
        const float BackIconUnits = 24f;
        // Bill widths and gaps are the concept's pixels.
        const float BalanceBillHeight = 52f;
        const float BillGap = 14f;
        const float BillArtWidth = 38f;
        const float BillArtHeight = 24f;
        // A word's measured width is exact, so a hair more keeps it from shrinking for rounding.
        const float WordSlack = 2f;

        [SerializeField] protected HiddenConfig config;
        [SerializeField] protected ShopArtSet art;
        [SerializeField] protected PrisonArtSet prisonArt;
        [SerializeField] protected Sprite square;
        [SerializeField] protected Font font;

        protected PlayerSave save;
        protected ViewConfig view;
        protected RectTransform content;
        protected TalkLayout layout;
        protected int room;

        Vector2 laidOut;
        FigurePicture figure;
        Image header, backIcon, balanceBill, wall, skirting, floor, spot, footShadow, speech, pointer;
        Text title, balance, speechName, speechWords;

        // Fires for the back arrow and the back key; the home closes the screen.
        public event Action Left;

        public bool IsOpen => gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public string TitleText => title.text;
        public string SpeechText => speechWords.text;
        public string NameText => speechName.text;
        public string BalanceText => balance.text;
        public Color WallColor => wall.color;

        protected abstract TalkLayout NewLayout(float width, float height);

        protected abstract FigurePicture.ArmTurns Arms { get; }

        // Pieces behind him: the window and what stands in the cell.
        protected abstract void BuildStage();

        // Pieces in front of him, then the rows and the buttons.
        protected abstract void BuildOwn();

        protected abstract void PlaceOwn();

        public void Bind(PlayerSave playerSave)
        {
            ViewUtil.DiscardChildren(transform);
            save = playerSave;
            view = config.view;
            figure = null;
            Build();
        }

        // Goes without telling anyone, for the home being closed under it.
        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Leave();
                return;
            }
            if (content.rect.size != laidOut) Relayout();
            Step(Time.unscaledDeltaTime);
        }

        // Time passing while the screen is open.
        public virtual void Step(float dt)
        {
        }

        protected void Leave() => Left?.Invoke();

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
            BackButton = ShopUi.Press(back, Leave);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            title = Words(content, "Title", view.text, TextAnchor.MiddleLeft);
            balance = Words(content, "Balance", view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            wall = ShopUi.Picture(content, "Wall", square, view.shop.stageWall);
            skirting = ShopUi.Picture(content, "Skirting", square, view.wallFront);
            floor = ShopUi.Picture(content, "Floor", square, view.shop.stageFloor);
            BuildStage();
            spot = ShopUi.Picture(content, "Spot", art.ui_disc, view.shop.spot);
            footShadow = ShopUi.Picture(content, "FootShadow", art.ui_disc, view.shop.footShadow);
            figure = new FigurePicture(content, "Figure", view.anim);

            speech = ShopUi.Picture(content, "Speech", square, view.text);
            pointer = ShopUi.Picture(speech.transform, "Pointer", prisonArt.sign_pointer, Color.white);
            speechName = Words(speech.transform, "SpeechName", view.prison.speaker, TextAnchor.MiddleLeft);
            speechWords = Words(speech.transform, "SpeechWords", view.background, TextAnchor.UpperLeft);
            BuildOwn();
        }

        protected Text Words(Transform parent, string name, Color color, TextAnchor anchor, string words = "")
        {
            Text text = ShopUi.Words(parent, name, font, color, anchor, words);
            ShopUi.ShrinkToFit(text);
            return text;
        }

        // Opens on a prisoner: he stands there dressed as himself, and the balance is read now.
        protected void OpenFor(int prisoner)
        {
            room = prisoner;
            DressedArt plain = art.prisoner.Dress(Look.Default);
            figure.Show(prisonArt.inmates[room - 1].Dress(plain), Facing4.Front, null, Arms);
            title.text = Strings.Get(Strings.Key.CellOf, Roster.Name(room));
            speechName.text = Roster.Name(room);
            balance.text = MoneyText.Of(save.Money);
            gameObject.SetActive(true);
            Relayout();
        }

        protected void Say(string words) => speechWords.text = words;

        // The floor and the walls take other colours for a bad end.
        protected void Paint(Color wallColor, Color skirtingColor, Color floorColor)
        {
            wall.color = wallColor;
            skirting.color = skirtingColor;
            floor.color = floorColor;
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = NewLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box icon = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, icon.W / BackIconUnits, icon.X + icon.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - icon.Y - icon.H / 2f);
            ShopUi.Place(title, layout.Title, TalkLayout.TitleFont * unit);
            PlaceMoney(balanceBill, balance, layout.Balance, BalanceBillHeight, TalkLayout.BalanceFont);

            ShopUi.Place(wall.rectTransform, layout.Wall);
            ShopUi.Place(skirting.rectTransform, layout.Skirting);
            ShopUi.Place(floor.rectTransform, layout.Floor);
            ShopUi.Place(spot.rectTransform, layout.Spot);
            ShopUi.Place(footShadow.rectTransform, layout.FootShadow);
            Box feet = layout.Feet;
            figure.Root.anchorMin = figure.Root.anchorMax = figure.Root.pivot = new Vector2(0f, 1f);
            figure.Root.anchoredPosition = new Vector2(feet.X, -feet.Y);
            figure.Resize(layout.FigureUnit);

            Box words = layout.Speech;
            ShopUi.Place(speech.rectTransform, words);
            Box tip = layout.SpeechPointer;
            ShopUi.Fit(pointer, TalkLayout.PointerUnit * unit, tip.X - words.W / 2f, words.H / 2f - tip.Y);
            ShopUi.Place(speechName, layout.SpeechName, TalkLayout.NameFont * unit);
            ShopUi.Place(speechWords, layout.SpeechWords, TalkLayout.SpeechFont * unit);
            PlaceOwn();
        }

        // Puts a drawing's own pivot on a point of the layout, which is measured from the corner.
        protected void PlaceAt(Image image, Box point, float unit) => ShopUi.Fit(image, unit, point.X - laidOut.x / 2f, laidOut.y / 2f - point.Y);

        // The bill, a gap and the amount, standing against the right edge of the box; the sizes are the concept's pixels.
        protected float PlaceMoney(Image bill, Text amount, Box right, float billHeight, float fontSize)
        {
            ShopUi.Place(amount, right, fontSize * layout.Unit);
            float left = right.Right - Measured(amount) - Gap - BillWidth(billHeight);
            PlaceBill(bill, billHeight, left + BillWidth(billHeight) / 2f, right.Y + right.H / 2f);
            return left;
        }

        // A bill's middle goes at x from the parent's left edge and y from its top.
        protected void PlaceBill(Image bill, float billHeight, float x, float y)
        {
            Rect parent = ((RectTransform)bill.transform.parent).rect;
            ShopUi.Fit(bill, billHeight * layout.Unit / BillArtHeight, x - parent.width / 2f, parent.height / 2f - y);
        }

        protected float BillWidth(float billHeight) => billHeight * layout.Unit * BillArtWidth / BillArtHeight;

        protected float Gap => BillGap * layout.Unit;

        // Words are measured at the size they were last placed in.
        protected static float Measured(Text text) => text.preferredWidth + WordSlack;
    }
}
