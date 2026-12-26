using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // What lies over the prison: names, the balance, the four buttons and the popup for being seen; the middle takes no touch, so the stick works there.
    public sealed class HomeScreen : MonoBehaviour
    {
        // Bill widths and gaps are the concept's pixels.
        const float BalanceBillWidth = 82f;
        const float BillGap = 14f;
        const float BillUnits = 38f;
        const int Buttons = HomeLayout.Buttons;
        // Where the two stand in the popup's picture, in art units from the middle.
        const float GuardX = 20f;
        const float PlayerX = 26f;
        const float AlertX = 4f;
        const float AlertY = -46f;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] PrisonArtSet prisonArt;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        sealed class Tag
        {
            public Image Face;
            public Text Label;
        }

        static readonly FigurePicture.ArmTurns PlayerArms = new FigurePicture.ArmTurns(HomeLayout.PopupPlayerNearTurn, HomeLayout.PopupPlayerFarTurn);

        ViewConfig view;
        HomeLayout layout;
        RectTransform content;
        Vector2 laidOut;
        int level;
        Look look = Look.Default;
        Vector2 youShown = new Vector2(float.NaN, float.NaN);
        Vec2 youAt;
        float youWidth;
        readonly Tag[] tags = new Tag[PrisonMap.Rooms];
        Tag you;
        readonly Button[] buttons = new Button[Buttons];
        readonly Text[] labels = new Text[Buttons];
        readonly Image[] icons = new Image[Buttons];
        Text escapeLevel;
        Image header, balanceBill, band;
        Text title, balance, hint;
        RectTransform seen, cover, panel;
        Image alert;
        Text seenTitle, seenText, okLabel;
        FigurePicture guardPicture, playerPicture;

        public event Action EscapeRequested;
        public event Action JobsRequested;
        public event Action KitRequested;
        public event Action ShopRequested;
        public event Action SeenRead;

        public bool IsOpen => gameObject.activeSelf;
        public bool SeenOpen => seen.gameObject.activeSelf;
        public Button EscapeButton => buttons[0];
        public Button JobsButton => buttons[1];
        public Button KitButton => buttons[2];
        public Button ShopButton => buttons[3];
        public Button OkButton { get; private set; }
        public Transform SeenCover => cover;
        public string TitleText => title.text;
        public string BalanceText => balance.text;
        public string HintText => hint.text;
        public string EscapeLevelText => escapeLevel.text;
        public string SeenTitleText => seenTitle.text;
        public string SeenText => seenText.text;
        public string YouText => you.Label.text;
        public Vector2 YouPosition => you.Face.rectTransform.anchoredPosition;

        public string TagText(int room) => tags[room].Label.text;

        public void Bind(int levelNumber)
        {
            level = levelNumber;
            view = config.view;
            ViewUtil.DiscardChildren(transform);
            laidOut = Vector2.zero;
            layout = null;
            youShown = new Vector2(float.NaN, float.NaN);
            Build();
        }

        public void Wear(Look next)
        {
            look = next;
            if (playerPicture != null) playerPicture.Show(art.prisoner.Dress(look), Facing4.Front, null, PlayerArms);
        }

        // Made for a change of what he has promised, never per frame, since it makes a string.
        public void ShowHint(string words) => hint.text = words;

        public void ShowMoney(int amount)
        {
            if (balance == null) return;
            balance.text = MoneyText.Of(amount);
            PlaceBalanceBill();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Relayout();
        }

        public void Hide() => gameObject.SetActive(false);

        public void ShowSeen(bool lostOne)
        {
            seenText.text = Strings.Get(lostOne ? Strings.Key.SeenLost : Strings.Key.SeenNothing);
            seen.gameObject.SetActive(true);
        }

        public void HideSeen() => seen.gameObject.SetActive(false);

        // Only moves the tag; its size is measured when the screen is laid out.
        public void MoveYou(Vec2 feet)
        {
            youAt = feet;
            if (layout == null) return;
            Box box = layout.You(feet.X, feet.Y, youWidth);
            var at = new Vector2(box.X, -box.Y);
            if (at == youShown) return;
            youShown = at;
            you.Face.rectTransform.anchoredPosition = at;
        }

        void Update()
        {
            if (SeenOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Read();
            if (content.rect.size != laidOut) Relayout();
        }

        void Read()
        {
            HideSeen();
            SeenRead?.Invoke();
        }

        void Build()
        {
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            // Only the band under the prison is solid, so a thumb in the middle reaches the stick.
            band = ShopUi.Picture(content, "Band", square, view.background);
            header = ShopUi.Picture(content, "Header", square, view.topBar);
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.Prison));
            ShopUi.ShrinkToFit(title);
            balance = ShopUi.Words(content, "Balance", font, view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            for (int room = 0; room < tags.Length; room++)
                tags[room] = NewTag("Tag" + room, room == 0 ? view.button : view.prison.tag, room == 0 ? view.buttonText : view.text,
                    Strings.Get(room == 0 ? Strings.Key.PrisonYourCell : Roster.NameKeys[room]));
            you = NewTag("You", view.button, view.buttonText, Strings.Get(Strings.Key.PrisonYou));

            hint = ShopUi.Words(content, "Hint", font, view.shop.muted, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.PrisonHint));
            ShopUi.ShrinkToFit(hint);

            buttons[0] = NewButton(0, view.button, view.buttonText, Strings.Get(Strings.Key.Escape), () => EscapeRequested?.Invoke(), null);
            escapeLevel = ShopUi.Words(buttons[0].transform, "EscapeLevel", font, view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.LevelNumber, level));
            ShopUi.ShrinkToFit(escapeLevel);
            labels[0].name = "EscapeLabel";
            buttons[1] = NewButton(1, view.wallFront, view.text, Strings.Get(Strings.Key.Jobs), () => JobsRequested?.Invoke(), prisonArt.Job(JobCatalogue.Laundry));
            buttons[2] = NewButton(2, view.wallFront, view.text, Strings.Get(Strings.Key.EscapeKit), () => KitRequested?.Invoke(), art.kit_bottle);
            buttons[3] = NewButton(3, view.wallFront, view.text, Strings.Get(Strings.Key.Shop), () => ShopRequested?.Invoke(), prisonArt.clothes_prisoners);
            for (int i = 1; i < Buttons; i++) labels[i].name = "ButtonLabel" + i;

            BuildSeen();
        }

        Tag NewTag(string name, Color face, Color text, string words)
        {
            var tag = new Tag { Face = ShopUi.Picture(content, name, square, face) };
            tag.Label = ShopUi.Words(tag.Face.transform, "Label", font, text, TextAnchor.MiddleCenter, words);
            ShopUi.Stretch(tag.Label.rectTransform);
            ShopUi.ShrinkToFit(tag.Label);
            return tag;
        }

        Button NewButton(int index, Color face, Color textColor, string words, UnityEngine.Events.UnityAction pressed, Sprite icon)
        {
            Image image = ShopUi.Picture(content, "Button" + index, square, face);
            Button button = ShopUi.Press(image, pressed);
            labels[index] = ShopUi.Words(image.transform, "Label", font, textColor, TextAnchor.MiddleCenter, words);
            ShopUi.ShrinkToFit(labels[index]);
            if (icon != null) icons[index] = ShopUi.Picture(image.transform, "Icon", icon, Color.white);
            return button;
        }

        void BuildSeen()
        {
            // Last, so it covers every button; the cover takes every touch the popup does not use.
            seen = ShopUi.Stretched(content, "Seen");
            Image dim = ShopUi.Picture(seen, "Cover", square, new Color(view.prison.dim.r, view.prison.dim.g, view.prison.dim.b, view.prison.dimAlpha));
            dim.raycastTarget = true;
            cover = dim.rectTransform;
            panel = ShopUi.Picture(seen, "Popup", square, view.wallFront).rectTransform;
            guardPicture = new FigurePicture(panel, "Guard", view.anim);
            playerPicture = new FigurePicture(panel, "Player", view.anim);
            guardPicture.Show(DressedArt.Plain(prisonArt.officer), Facing4.Front, null,
                new FigurePicture.ArmTurns(HomeLayout.PopupGuardNearTurn, HomeLayout.PopupGuardFarTurn));
            playerPicture.Show(art.prisoner.Dress(look), Facing4.Front, null, PlayerArms);
            alert = ShopUi.Picture(panel, "Alert", prisonArt.sign_alert, Color.white);
            seenTitle = ShopUi.Words(panel, "SeenTitle", font, view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.SeenTitle));
            ShopUi.ShrinkToFit(seenTitle);
            seenText = ShopUi.Words(panel, "SeenText", font, view.shop.muted, TextAnchor.UpperCenter);
            ShopUi.ShrinkToFit(seenText);
            Image ok = ShopUi.Picture(panel, "Ok", square, view.button);
            OkButton = ShopUi.Press(ok, Read);
            okLabel = ShopUi.Words(ok.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.Ok));
            ShopUi.Stretch(okLabel.rectTransform);
            ShopUi.ShrinkToFit(okLabel);
            seen.gameObject.SetActive(false);
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = new HomeLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;
            Vector2 screen = ((RectTransform)transform).rect.size;

            // The header's colour goes on above the safe area, up behind a cutout.
            ShopUi.Place(header.rectTransform, new Box(0f, -screen.y, layout.Header.W, screen.y + layout.Header.H));
            Box block = layout.Block;
            ShopUi.Place(band.rectTransform, new Box(-screen.x, block.Bottom, laidOut.x + 2f * screen.x, laidOut.y - block.Bottom + screen.y));
            ShopUi.Place(title, layout.Title, HomeLayout.TitleFont * unit);
            ShopUi.Place(balance, layout.Balance, HomeLayout.BalanceFont * unit);
            ShopUi.Place(hint, layout.Hint, HomeLayout.HintFont * unit);

            for (int room = 0; room < tags.Length; room++) PlaceTag(tags[room], layout.Tag(room, TextWidth(tags[room])));
            youWidth = TextWidth(you);
            ShopUi.Place(you.Face.rectTransform, layout.You(youAt.X, youAt.Y, youWidth));
            youShown = new Vector2(float.NaN, float.NaN);
            MoveYou(youAt);

            for (int i = 0; i < Buttons; i++) PlaceButton(i);
            PlaceSeen();
            PlaceBalanceBill();
        }

        float TextWidth(Tag tag)
        {
            tag.Label.fontSize = tag.Label.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.TagFont * layout.Unit);
            tag.Label.resizeTextMinSize = tag.Label.fontSize / 2;
            return tag.Label.preferredWidth;
        }

        void PlaceTag(Tag tag, Box box)
        {
            ShopUi.Place(tag.Face.rectTransform, box);
            tag.Label.fontSize = tag.Label.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.TagFont * layout.Unit);
            tag.Label.resizeTextMinSize = tag.Label.fontSize / 2;
        }

        void PlaceButton(int i)
        {
            float unit = layout.Unit;
            Box box = layout.Button(i);
            ShopUi.Place((RectTransform)buttons[i].transform, box);
            Text label = labels[i];
            if (i == 0)
            {
                ShopUi.Place(label, layout.EscapeLabel, HomeLayout.EscapeFont * unit);
                ShopUi.Place(escapeLevel, layout.EscapeLevel, HomeLayout.LevelFont * unit);
                return;
            }
            ShopUi.Place(label, layout.ButtonLabel, HomeLayout.ButtonFont * unit);
            Box icon = layout.ButtonIcon;
            ShopUi.Fit(icons[i], unit * HomeLayout.IconPixels / HomeLayout.IconArtUnits, 0f, box.H / 2f - icon.Y - icon.H / 2f);
        }

        void PlaceSeen()
        {
            float unit = layout.Unit;
            Vector2 screen = ((RectTransform)transform).rect.size;
            ShopUi.Place(cover, new Box(-screen.x, -screen.y, laidOut.x + 2f * screen.x, laidOut.y + 2f * screen.y));
            Box popup = layout.Popup;
            ShopUi.Place(panel, popup);
            ShopUi.Place(seenTitle, layout.PopupTitle, HomeLayout.PopupTitleFont * unit);
            ShopUi.Place(seenText, layout.PopupText, HomeLayout.PopupTextFont * unit);
            ShopUi.Place((RectTransform)OkButton.transform, layout.PopupOk);
            okLabel.fontSize = okLabel.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.PopupOkFont * unit);
            okLabel.resizeTextMinSize = okLabel.fontSize / 2;

            float art = HomeLayout.PopupArtUnit * unit;
            PlaceFigure(guardPicture, layout.PopupArt(-GuardX, HomeLayout.PopupFeetY), art);
            PlaceFigure(playerPicture, layout.PopupArt(PlayerX, HomeLayout.PopupFeetY), art);
            Box sign = layout.PopupArt(AlertX, AlertY);
            ShopUi.Fit(alert, art, sign.X - popup.W / 2f, popup.H / 2f - sign.Y);
        }

        static void PlaceFigure(FigurePicture figure, Box feet, float unit)
        {
            figure.Root.anchorMin = figure.Root.anchorMax = figure.Root.pivot = new Vector2(0f, 1f);
            figure.Root.anchoredPosition = new Vector2(feet.X, -feet.Y);
            figure.Resize(unit);
        }

        void PlaceBalanceBill()
        {
            if (layout == null) return;
            float unit = layout.Unit;
            Box box = layout.Balance;
            Rect parent = ((RectTransform)balanceBill.transform.parent).rect;
            float x = box.Right - balance.preferredWidth - (BillGap + BalanceBillWidth / 2f) * unit;
            ShopUi.Fit(balanceBill, BalanceBillWidth / BillUnits * unit, x - parent.width / 2f, parent.height / 2f - (box.Y + box.H / 2f));
        }
    }
}
