using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // Draws the shop model and hands taps to it; it builds its own children, so the scene only holds this component.
    public sealed class ShopScreen : MonoBehaviour
    {
        // The stage in the concept's art units, y down with the soles at 31.
        static readonly Box Window = new Box(-43f, -42.5f, 0f, 0f);
        static readonly Box CrateTop = new Box(28f, -2f, 31f, 6f);
        static readonly Box CrateFront = new Box(28f, 4f, 31f, 14f);
        static readonly Box Spot = new Box(-27f, 25.5f, 54f, 13f);
        static readonly Box FootShadow = new Box(-14f, 28.2f, 28f, 6.4f);
        const float SkirtingY = 18f;
        const float FloorY = 22f;
        const float SolesY = 31f;
        const float BeamTopY = -64f;
        const float BeamBottomY = 34f;
        const float BeamTopHalf = 9f;
        const float BeamBottomHalf = 34f;
        const float BackIconUnits = 24f;
        // No ad is built; the layout keeps its place for it.
        const bool AdCard = false;

        static readonly Facing4[] Turns = { Facing4.Front, Facing4.Left, Facing4.Back, Facing4.Right };

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        sealed class TabView
        {
            public ShopTab Tab;
            public Image Face;
            public Button Button;
            public Image Line;
            public Text Label;
            public RectTransform Grid;
            // Made when the tab is first shown, so opening the shop does not build every picture at once.
            public ShopCard[] Cards;
            public PackCard[] Packs = new PackCard[0];
        }

        ShopModel shop;
        ViewConfig view;
        TabView[] tabs = new TabView[0];
        ShopLayout layout;
        RectTransform content;
        Vector2 laidOut;
        int turn;
        float messageLeft;

        Image header, backIcon, preview, skirting, floor, stageWindow, crateTop, crateFront, spot, footShadow, tabBar, turnLeftFace, turnRightFace,
            turnLeftIcon, turnRightIcon, messageBox, messageLine, balanceBill, amountBill;
        BeamGraphic beam;
        FigurePicture figure;
        Text title, itemName, note, actionLabel, restoreLabel, messageLabel, balance, amountName;

        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;
        public Facing4 Facing => Turns[turn];
        public Button BackButton { get; private set; }
        public Button ActionButton { get; private set; }
        public Button RestoreButton { get; private set; }
        public Button TurnLeftButton { get; private set; }
        public Button TurnRightButton { get; private set; }
        public string ActionText => actionLabel.text;
        public string Message => messageBox.gameObject.activeSelf ? messageLabel.text : "";
        public int TabCount => tabs.Length;
        public int CardCount => Current.Cards.Length;
        public int PackCount => Current.Packs.Length;
        public string BalanceText => balance.text;
        public string AmountText => amountName.gameObject.activeSelf ? amountName.text : "";
        public string NoteText => note.text;

        public Button TabButton(int index) => tabs[index].Button;
        public Button CardButton(string id) => Card(id)?.Button;
        public bool IsTagged(string id) => Card(id).Tagged;
        public string PriceText(string id) => Card(id).PriceText;
        public Button PackButton(string id) => Pack(id)?.Button;
        public string PackPriceText(string id) => Pack(id).PriceText;
        public string PackAmountText(string id) => Pack(id).AmountText;

        TabView Current => tabs.First(t => t.Tab == shop.Tab);

        ShopCard Card(string id) => Current.Cards.FirstOrDefault(c => c.Item.Id == id);

        PackCard Pack(string id) => Current.Packs.FirstOrDefault(p => p.Pack.id == id);

        public void Bind(ShopModel model)
        {
            if (shop != null)
            {
                shop.Changed -= Refresh;
                shop.Said -= Say;
            }
            ViewUtil.DiscardChildren(transform);
            shop = model;
            view = config.view;
            Build();
            shop.Changed += Refresh;
            shop.Said += Say;
        }

        void OnDestroy()
        {
            if (shop == null) return;
            shop.Changed -= Refresh;
            shop.Said -= Say;
        }

        // An answer that came while the shop was shut is told once, as it opens.
        public void Open(ShopTab tab = null)
        {
            turn = 0;
            HideMessage();
            gameObject.SetActive(true);
            shop.Open(tab);
            Relayout();
            if (shop.Message.Length > 0) Say(shop.Message);
        }

        public void Close()
        {
            if (!IsOpen) return;
            shop.Close();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Update()
        {
            // Escape on a keyboard; whether Android's back gesture also arrives here is not yet shown on a device.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            Tick(Time.unscaledDeltaTime);
            if (content.rect.size != laidOut) Relayout();
        }

        public void Tick(float seconds)
        {
            if (messageLeft <= 0f) return;
            messageLeft -= seconds;
            if (messageLeft <= 0f) HideMessage();
        }

        void Say(string text)
        {
            messageLabel.text = text;
            messageLeft = view.shop.messageSeconds;
            messageBox.gameObject.SetActive(true);
        }

        void HideMessage()
        {
            messageLeft = 0f;
            messageBox.gameObject.SetActive(false);
        }

        void Turn(int step)
        {
            turn = (turn + step + Turns.Length) % Turns.Length;
            ShowFigure();
        }

        void ShowFigure() => figure.Show(art.prisoner.Dress(shop.Shown), Facing);

        void Build()
        {
            Color bar = view.topBar;
            Image background = ShopUi.Picture(transform, "Background", square, view.background);
            ShopUi.Stretch(background.rectTransform);
            // Swallows every touch the shop itself does not use, so none reaches the panel behind.
            background.raycastTarget = true;

            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, bar);
            Image back = ShopUi.Picture(content, "Back", square, Color.clear);
            BackButton = ShopUi.Press(back, Close);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            title = ShopUi.Label(content, "Title", font, view.text, TextAnchor.MiddleLeft);
            title.text = Strings.Get(Strings.Key.Shop);
            balance = ShopUi.Label(content, "Balance", font, view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            BuildStage();

            tabBar = ShopUi.Picture(content, "TabBar", square, bar);
            tabs = shop.Tabs.Select(BuildTab).ToArray();

            itemName = ShopUi.Label(content, "ItemName", font, view.text, TextAnchor.MiddleLeft);
            amountName = ShopUi.Label(content, "AmountName", font, view.kit.money, TextAnchor.MiddleLeft);
            amountBill = ShopUi.Picture(content, "AmountBill", art.ui_bill, Color.white);
            note = ShopUi.Label(content, "Note", font, view.shop.muted, TextAnchor.MiddleRight);
            Image action = ShopUi.Picture(content, "Action", square, view.button);
            ActionButton = ShopUi.Press(action, shop.Press);
            actionLabel = ShopUi.Label(action.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter);
            ShopUi.Stretch(actionLabel.rectTransform);
            RestoreButton = ShopUi.Press(ShopUi.Picture(content, "Restore", square, Color.clear), shop.Restore);
            restoreLabel = ShopUi.Label(content, "RestoreLabel", font, view.shop.muted, TextAnchor.MiddleCenter);
            restoreLabel.text = Strings.Get(Strings.Key.RestorePurchases);

            messageBox = ShopUi.Picture(content, "Message", square, view.background);
            messageLine = ShopUi.Picture(messageBox.transform, "Line", square, view.button);
            messageLabel = ShopUi.Label(messageBox.transform, "Label", font, view.text, TextAnchor.MiddleCenter);
            ShopUi.Stretch(messageLabel.rectTransform);
            ShopUi.ShrinkToFit(messageLabel);
            HideMessage();
        }

        void BuildStage()
        {
            preview = ShopUi.Picture(content, "Preview", square, view.shop.stageWall);
            preview.gameObject.AddComponent<RectMask2D>();
            Transform stage = preview.transform;
            skirting = ShopUi.Picture(stage, "Skirting", square, view.wallFront);
            floor = ShopUi.Picture(stage, "Floor", square, view.shop.stageFloor);
            stageWindow = ShopUi.Picture(stage, "Window", art.stage_window, Color.white);
            crateTop = ShopUi.Picture(stage, "CrateTop", square, view.crate);
            crateFront = ShopUi.Picture(stage, "CrateFront", square, view.crateFront);
            beam = ShopUi.Node(stage, "Beam").gameObject.AddComponent<BeamGraphic>();
            beam.color = view.shop.beam;
            beam.raycastTarget = false;
            spot = ShopUi.Picture(stage, "Spot", art.ui_disc, view.shop.spot);
            footShadow = ShopUi.Picture(stage, "FootShadow", art.ui_disc, view.shop.footShadow);
            figure = new FigurePicture(stage, "Figure", view.anim);

            TurnLeftButton = BuildTurn("TurnLeft", -1, out turnLeftFace, out turnLeftIcon);
            TurnRightButton = BuildTurn("TurnRight", 1, out turnRightFace, out turnRightIcon);
            turnRightIcon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        Button BuildTurn(string name, int step, out Image face, out Image icon)
        {
            Image tap = ShopUi.Picture(content, name, square, Color.clear);
            face = ShopUi.Picture(tap.transform, "Face", square, view.wallFront);
            icon = ShopUi.Picture(face.transform, "Icon", art.ui_turn, view.text);
            return ShopUi.Press(tap, () => Turn(step));
        }

        TabView BuildTab(ShopTab tab)
        {
            var made = new TabView { Tab = tab, Face = ShopUi.Picture(content, "Tab_" + tab.LabelKey, square, view.topBar) };
            made.Button = ShopUi.Press(made.Face, () => shop.SelectTab(tab));
            made.Line = ShopUi.Picture(made.Face.transform, "Line", square, view.button);
            made.Label = ShopUi.Label(made.Face.transform, "Label", font, view.shop.muted, TextAnchor.MiddleCenter);
            made.Label.text = Strings.Get(tab.LabelKey);
            ShopUi.Stretch(made.Label.rectTransform);
            made.Grid = ShopUi.Stretched(content, "Cards_" + tab.LabelKey);
            return made;
        }

        void Refresh()
        {
            if (!IsOpen) return;
            foreach (TabView tab in tabs)
            {
                bool current = tab.Tab == shop.Tab;
                tab.Face.color = current ? view.background : view.topBar;
                tab.Label.color = current ? view.text : view.shop.muted;
                tab.Line.enabled = current;
                tab.Grid.gameObject.SetActive(current);
                if (current) FillTab(tab);
            }
            ShowFigure();
            ShowSelected();
        }

        void FillTab(TabView tab)
        {
            if (tab.Cards == null)
            {
                tab.Cards = Catalogue.InSlot(tab.Tab.Slot).Select(item => new ShopCard(tab.Grid, item, art, square, font, view, shop.Tap)).ToArray();
                if (tab.Tab == ShopTab.Money)
                    tab.Packs = shop.Packs.Select((pack, i) => new PackCard(tab.Grid, pack, i, art, square, font, view, shop.TapPack)).ToArray();
                if (layout != null) PlaceCards(tab);
            }
            foreach (ShopCard card in tab.Cards) card.Refresh(shop);
            foreach (PackCard pack in tab.Packs) pack.Refresh(shop);
        }

        void ShowSelected()
        {
            itemName.text = shop.Selected == null ? "" : Strings.Get(shop.Selected.NameKey);
            note.text = shop.Note == null ? "" : Strings.Get(shop.Note);
            PlaceMoney();

            ShopButton button = shop.Button;
            ActionButton.gameObject.SetActive(button != ShopButton.Hidden);
            ActionButton.interactable = button != ShopButton.InUse;
            bool green = button == ShopButton.Buy || button == ShopButton.Use;
            ActionButton.targetGraphic.color = green ? view.button : button == ShopButton.TakeOff ? view.wall : view.wallFront;
            actionLabel.color = green ? view.buttonText : button == ShopButton.TakeOff ? view.text : view.shop.muted;
            switch (button)
            {
                case ShopButton.Buy:
                    actionLabel.text = Strings.Get(Strings.Key.BuyFor, shop.Price(shop.Pack != null ? shop.Pack.id : shop.Selected.Id));
                    break;
                case ShopButton.Use:
                    actionLabel.text = Strings.Get(Strings.Key.Use);
                    break;
                case ShopButton.TakeOff:
                    actionLabel.text = Strings.Get(Strings.Key.TakeOff);
                    break;
                case ShopButton.InUse:
                    actionLabel.text = Strings.Get(Strings.Key.InUse);
                    break;
            }
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = new ShopLayout(laidOut.x, laidOut.y, tabs.Length, AdCard);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            ShopUi.Place((RectTransform)BackButton.transform, layout.BackTap);
            Box back = layout.BackIcon;
            Box tap = layout.BackTap;
            ShopUi.Fit(backIcon, back.W / BackIconUnits, back.X + back.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - back.Y - back.H / 2f);
            ShopUi.Place(title, layout.Title, ShopLayout.TitleFont * unit);

            PlaceStage();

            ShopUi.Place(tabBar.rectTransform, layout.TabBar);
            for (int i = 0; i < tabs.Length; i++)
            {
                TabView tab = tabs[i];
                Box box = layout.Tab(i);
                ShopUi.Place(tab.Face.rectTransform, box);
                ShopUi.Place(tab.Line.rectTransform, new Box(0f, 0f, box.W, ShopLayout.TabLine * unit));
                tab.Label.fontSize = Mathf.RoundToInt(ShopLayout.TabFont * unit);
                if (tab.Cards != null) PlaceCards(tab);
            }

            ShopUi.Place(itemName, layout.ItemName, ShopLayout.NameFont * unit);
            ShopUi.Place(note, layout.Note, ShopLayout.NoteFont * unit);
            ShopUi.Place((RectTransform)ActionButton.transform, layout.Button);
            actionLabel.fontSize = Mathf.RoundToInt(ShopLayout.ButtonFont * unit);
            ShopUi.Place((RectTransform)RestoreButton.transform, layout.RestoreTap);
            ShopUi.Place(restoreLabel, layout.RestoreText, ShopLayout.NoteFont * unit);
            PlaceMoney();
        }

        // On the money tab the balance joins the title row and the amount stands where the item's name does; the message moves aside for the balance.
        void PlaceMoney()
        {
            if (layout == null) return;
            float unit = layout.Unit;
            bool money = shop.Tab == ShopTab.Money;
            balance.gameObject.SetActive(money);
            balanceBill.gameObject.SetActive(money);
            amountName.gameObject.SetActive(money);
            amountBill.gameObject.SetActive(money);
            RestoreButton.gameObject.SetActive(!money);
            restoreLabel.gameObject.SetActive(!money);
            Box message = layout.Message;
            if (money)
            {
                Box box = layout.Balance;
                ShopUi.Place(balance, box, ShopLayout.BalanceFont * unit);
                balance.text = MoneyText.Of(shop.Money);
                float billLeft = box.Right - balance.preferredWidth - (ShopLayout.BillGap + ShopLayout.BalanceBillWidth) * unit;
                ShopUi.PlaceBill(balanceBill, ShopLayout.BalanceBillWidth, unit, billLeft + ShopLayout.BalanceBillWidth * unit / 2f, box.Y + box.H / 2f);
                message = layout.MessageBeside(billLeft);

                Box name = layout.ItemName;
                float bill = ShopLayout.NameBillWidth * unit;
                float gap = ShopLayout.BillGap * unit;
                amountName.text = shop.Pack == null ? "" : MoneyText.Of(shop.Pack.money);
                ShopUi.Place(amountName, new Box(name.X + bill + gap, name.Y, name.W - bill - gap, name.H), ShopLayout.NameFont * unit);
                ShopUi.PlaceBill(amountBill, ShopLayout.NameBillWidth, unit, name.X + bill / 2f, name.Y + name.H / 2f);
            }

            float line = ShopLayout.MessageLine * unit;
            ShopUi.Place(messageBox.rectTransform, message);
            ShopUi.Place(messageLine.rectTransform, new Box(0f, message.H - line, message.W, line));
            messageLabel.fontSize = Mathf.RoundToInt(ShopLayout.MessageFont * unit);
            messageLabel.resizeTextMaxSize = messageLabel.fontSize;
            messageLabel.resizeTextMinSize = messageLabel.fontSize / 2;
        }

        void PlaceCards(TabView tab)
        {
            for (int i = 0; i < tab.Cards.Length; i++) tab.Cards[i].Relayout(layout, i);
            for (int i = 0; i < tab.Packs.Length; i++) tab.Packs[i].Relayout(layout, i);
        }

        void PlaceStage()
        {
            Box stage = layout.Preview;
            float unit = layout.ArtUnit;
            ShopUi.Place(preview.rectTransform, stage);
            float skirtingY = layout.Art(0f, SkirtingY, 0f, SkirtingY).Y;
            float floorY = layout.Art(0f, FloorY, 0f, FloorY).Y;
            ShopUi.Place(skirting.rectTransform, new Box(0f, skirtingY, stage.W, floorY - skirtingY));
            ShopUi.Place(floor.rectTransform, new Box(0f, floorY, stage.W, stage.H - floorY));
            OnStage(stageWindow, Window.X, Window.Y);
            ShopUi.Place(crateTop.rectTransform, Drawn(CrateTop));
            ShopUi.Place(crateFront.rectTransform, Drawn(CrateFront));

            // On a tall screen the lamp hangs higher, so the light still starts at the ceiling.
            float beamTop = Mathf.Min(layout.Art(0f, BeamTopY, 0f, BeamTopY).Y, 0f);
            Box light = layout.Art(-BeamBottomHalf, BeamTopY, BeamBottomHalf, BeamBottomY);
            ShopUi.Place(beam.rectTransform, new Box(light.X, beamTop, light.W, light.Bottom - beamTop));
            beam.TopShare = BeamTopHalf / BeamBottomHalf;
            ShopUi.Place(spot.rectTransform, Drawn(Spot));
            ShopUi.Place(footShadow.rectTransform, Drawn(FootShadow));
            Vector2 soles = FromMiddle(0f, SolesY);
            figure.Root.anchoredPosition = soles;
            figure.Resize(unit);

            PlaceTurn(TurnLeftButton, turnLeftFace, turnLeftIcon, layout.TurnLeftTap, layout.TurnLeft);
            PlaceTurn(TurnRightButton, turnRightFace, turnRightIcon, layout.TurnRightTap, layout.TurnRight);
        }

        void PlaceTurn(Button button, Image face, Image icon, Box tap, Box box)
        {
            ShopUi.Place((RectTransform)button.transform, tap);
            ShopUi.Place(face.rectTransform, new Box(box.X - tap.X, box.Y - tap.Y, box.W, box.H));
            ShopUi.Fit(icon, layout.ArtUnit, 0f, 0f);
        }

        Box Drawn(Box art) => layout.Art(art.X, art.Y, art.Right, art.Bottom);

        void OnStage(Image image, float x, float y)
        {
            Vector2 at = FromMiddle(x, y);
            ShopUi.Fit(image, layout.ArtUnit, at.x, at.y);
        }

        Vector2 FromMiddle(float x, float y)
        {
            Box at = layout.Art(x, y, x, y);
            return new Vector2(at.X - layout.Preview.W / 2f, layout.Preview.H / 2f - at.Y);
        }
    }
}
