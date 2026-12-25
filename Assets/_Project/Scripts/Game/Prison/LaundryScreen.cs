using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The laundry job: pieces come along a belt and are dragged into their baskets; it plays what the sort says and never decides anything.
    public sealed class LaundryScreen : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float BackIconUnits = 24f;
        // Bill widths and gaps are the concept's pixels.
        const float PayBillWidth = 82f;
        const float BillGap = 14f;
        const float BillArtWidth = 38f;
        const int NoPointer = -1;
        const int NoPlace = -1;
        const int NoBasket = -1;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] PrisonArtSet prisonArt;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        // A piece on the belt, in the layout's pixels; it glides to its target while nothing holds it.
        sealed class Piece
        {
            public Image Image;
            public Vector2 Position;
            public Vector2 Target;
            public bool Gliding;
        }

        LaundrySort sort;
        int pay;
        ViewConfig view;
        LaundryLayout layout;
        RectTransform content;
        Vector2 laidOut;
        readonly Piece[] pieces = new Piece[LaundryLayout.Places];
        readonly Image[] baskets = new Image[LaundryLayout.Baskets];
        readonly Image[,] shirts = new Image[LaundryLayout.Baskets, LaundryLayout.BasketPieces];
        readonly Text[] labels = new Text[LaundryLayout.Baskets];
        readonly Image[] washers = new Image[LaundryLayout.Baskets];
        readonly Image[] rollers = new Image[LaundryLayout.Rollers * 2];
        readonly int[] counts = new int[LaundryLayout.Baskets];
        RectTransform pieceRoot;
        DashedFrameGraphic frame;
        Image header, backIcon, payBill, wall, ledge, belt, beltTop, track, fill, trackLeft, trackRight, fillLeft, fillRight;
        Text title, payText, sorted, seconds, hint, okLabel;
        int held = NoPlace;
        int pointer = NoPointer;
        int framed = NoBasket;
        int shownSeconds = -1;
        bool finished;

        public event Action Finished;
        public event Action<bool> Left;

        public bool IsOpen => gameObject.activeSelf;
        public bool IsHolding => held != NoPlace;
        public int FramedBasket => framed;
        public Graphic FrameGraphic => frame;
        public LaundryLayout Layout => layout;
        public Button BackButton { get; private set; }
        public Button OkButton { get; private set; }
        public string SortedText => sorted.text;
        public string SecondsText => seconds.text;
        public bool HintVisible => hint.gameObject.activeSelf;
        public float BarShare => sort == null ? 0f : (float)sort.Sorted / sort.Total;

        public int BasketCount(int basket) => counts[basket];

        public Vector2 PiecePosition(int place) => pieces[place].Position;

        public void Bind()
        {
            ViewUtil.DiscardChildren(transform);
            view = config.view;
            sort = null;
            Build();
        }

        public void Open(LaundrySort job, int payment)
        {
            sort = job;
            pay = payment;
            finished = job.Done;
            held = NoPlace;
            pointer = NoPointer;
            framed = NoBasket;
            shownSeconds = -1;
            Array.Clear(counts, 0, counts.Length);
            gameObject.SetActive(true);
            Relayout();
        }

        // Goes without telling anyone, for the home being closed under it.
        public void Hide()
        {
            DropHeld();
            gameObject.SetActive(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            DropHeld();
            gameObject.SetActive(false);
            Left?.Invoke(sort != null && sort.Done);
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            Refit();
            Step(Mathf.Min(Time.deltaTime, config.stealth.move.maxTick));
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) DropHeld();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) DropHeld();
        }

        void Build()
        {
            Image background = ShopUi.Picture(transform, "Background", square, view.background);
            ShopUi.Stretch(background.rectTransform);
            // The pieces are dragged on this; it also swallows every touch the screen does not use.
            background.raycastTarget = true;
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, view.topBar);
            wall = ShopUi.Picture(content, "Wall", square, view.prison.laundryWall);
            ledge = ShopUi.Picture(content, "Ledge", square, view.wallFront);
            for (int i = 0; i < washers.Length; i++) washers[i] = ShopUi.Picture(content, "Washer" + i, prisonArt.job_laundry, Color.white);
            belt = ShopUi.Picture(content, "Belt", square, view.wallFront);
            beltTop = ShopUi.Picture(content, "BeltTop", square, view.prison.beltTop);
            for (int i = 0; i < LaundryLayout.Rollers; i++)
            {
                rollers[2 * i] = ShopUi.Picture(content, "Roller" + i, art.ui_disc, view.wall);
                rollers[2 * i + 1] = ShopUi.Picture(content, "RollerHub" + i, art.ui_disc, view.background);
            }

            BackButton = BuildBack();
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.JobLaundry));
            ShopUi.ShrinkToFit(title);
            payText = ShopUi.Words(content, "Pay", font, view.kit.money, TextAnchor.MiddleRight);
            ShopUi.ShrinkToFit(payText);
            payBill = ShopUi.Picture(content, "PayBill", art.ui_bill, Color.white);
            sorted = ShopUi.Words(content, "Sorted", font, view.text, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(sorted);
            seconds = ShopUi.Words(content, "Seconds", font, view.text, TextAnchor.MiddleRight);
            track = ShopUi.Picture(content, "Track", square, view.background);
            trackLeft = ShopUi.Picture(content, "TrackCapLeft", art.ui_disc, view.background);
            trackRight = ShopUi.Picture(content, "TrackCapRight", art.ui_disc, view.background);
            fill = ShopUi.Picture(content, "Fill", square, view.prison.barFill);
            fillLeft = ShopUi.Picture(content, "FillCapLeft", art.ui_disc, view.prison.barFill);
            fillRight = ShopUi.Picture(content, "FillCapRight", art.ui_disc, view.prison.barFill);

            for (int i = 0; i < baskets.Length; i++)
            {
                for (int n = 0; n < LaundryLayout.BasketPieces; n++) shirts[i, n] = ShopUi.Picture(content, "Shirt" + i + n, prisonArt.Clothes((ClothesKind)i), Color.white);
                baskets[i] = ShopUi.Picture(content, "Basket" + i, prisonArt.laundry_basket, Color.white);
                labels[i] = ShopUi.Words(content, "Label" + i, font, view.text, TextAnchor.MiddleCenter, Strings.Get(LabelKey((ClothesKind)i)));
                ShopUi.ShrinkToFit(labels[i]);
            }

            frame = ShopUi.Node(content, "Frame").gameObject.AddComponent<DashedFrameGraphic>();
            frame.color = view.button;
            frame.raycastTarget = false;
            frame.gameObject.SetActive(false);

            pieceRoot = ShopUi.Stretched(content, "Pieces");
            for (int place = 0; place < pieces.Length; place++)
                pieces[place] = new Piece { Image = ShopUi.Picture(pieceRoot, "Piece" + place, null, Color.white) };

            hint = ShopUi.Words(content, "Hint", font, view.shop.muted, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(hint);
            Image ok = ShopUi.Picture(content, "Ok", square, view.button);
            OkButton = ShopUi.Press(ok, Close);
            okLabel = ShopUi.Words(ok.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.Ok));
            ShopUi.Stretch(okLabel.rectTransform);
            ShopUi.ShrinkToFit(okLabel);
        }

        Button BuildBack()
        {
            Image back = ShopUi.Picture(content, "Back", square, Color.clear);
            Button button = ShopUi.Press(back, Close);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            return button;
        }

        static string LabelKey(ClothesKind kind)
        {
            switch (kind)
            {
                case ClothesKind.Prisoners: return Strings.Key.LaundryPrisoners;
                case ClothesKind.Sheets: return Strings.Key.LaundrySheets;
                case ClothesKind.Guards: return Strings.Key.LaundryGuards;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        // Only when the screen's size changed, so a held piece is not dropped by a layout that would change nothing.
        public void Refit()
        {
            if (content.rect.size != laidOut) Relayout();
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            DropHeld();
            laidOut = content.rect.size;
            layout = new LaundryLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box icon = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, icon.W / BackIconUnits, icon.X + icon.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - icon.Y - icon.H / 2f);
            ShopUi.Place(title, layout.Title, LaundryLayout.TitleFont * unit);
            ShopUi.Place(payText, layout.Pay, LaundryLayout.PayFont * unit);
            ShopUi.Place(sorted, layout.Sorted, LaundryLayout.CountFont * unit);
            ShopUi.Place(seconds, layout.Seconds, LaundryLayout.CountFont * unit);
            ShopUi.Place(hint, layout.Hint, LaundryLayout.HintFont * unit);
            PlaceBar(track, trackLeft, trackRight, layout.Bar);

            ShopUi.Place(wall.rectTransform, layout.Wall);
            ShopUi.Place(ledge.rectTransform, layout.Ledge);
            ShopUi.Place(belt.rectTransform, layout.Belt);
            ShopUi.Place(beltTop.rectTransform, layout.BeltTop);
            for (int i = 0; i < LaundryLayout.Rollers; i++)
            {
                Box roller = layout.Roller(i);
                ShopUi.Place(rollers[2 * i].rectTransform, roller);
                float hub = roller.W / 3f;
                ShopUi.Place(rollers[2 * i + 1].rectTransform, new Box(roller.X + (roller.W - hub) / 2f, roller.Y + (roller.H - hub) / 2f, hub, hub));
            }
            for (int i = 0; i < LaundryLayout.Baskets; i++) PlaceBasket(i);

            frame.Style(LaundryLayout.FrameRadius * unit, LaundryLayout.FrameStroke * unit, LaundryLayout.FrameDash * unit, LaundryLayout.FrameGap * unit);
            ShopUi.Place((RectTransform)OkButton.transform, layout.Finish);
            okLabel.fontSize = okLabel.resizeTextMaxSize = Mathf.RoundToInt(LaundryLayout.ButtonFont * unit);
            okLabel.resizeTextMinSize = okLabel.fontSize / 2;
            framed = NoBasket;
            frame.gameObject.SetActive(false);
            if (sort != null) ShowAll();
        }

        void PlaceBasket(int i)
        {
            float unit = layout.Unit;
            Box rim = layout.BasketMiddle(i);
            ShopUi.Place(labels[i], layout.BasketLabel(i), LaundryLayout.LabelFont * unit);
            AtPoint(baskets[i], LaundryLayout.BasketUnit * unit, rim.X, rim.Y);
            AtPoint(washers[i], LaundryLayout.WasherUnit * unit, layout.Washer(i).X, layout.Washer(i).Y);
            for (int n = 0; n < LaundryLayout.BasketPieces; n++)
            {
                Box at = layout.BasketPiece(i, n);
                AtPoint(shirts[i, n], LaundryLayout.BasketPieceUnit * unit, at.X, at.Y);
                shirts[i, n].rectTransform.localRotation = Quaternion.Euler(0f, 0f, LaundryLayout.BasketPieceTurn(n));
            }
        }

        // A sprite's own pivot on a point of the layout.
        void AtPoint(Image image, float unit, float x, float y) => ShopUi.Fit(image, unit, x - laidOut.x / 2f, laidOut.y / 2f - y);

        // Everything the sort decides, shown again from scratch.
        void ShowAll()
        {
            for (int place = 0; place < pieces.Length; place++)
            {
                Refill(place);
                pieces[place].Position = pieces[place].Target;
                pieces[place].Gliding = false;
                ApplyPiece(place);
            }
            ShowShirts();
            ShowCounter();
            seconds.text = "";
            shownSeconds = -1;
            ShowSeconds();
            payText.text = MoneyText.Gain(pay);
            PlacePayBill();
            hint.text = Strings.Get(Strings.Key.LaundryHint, sort.Total);
            ShowEnd();
        }

        // The pay can differ from the one announced, when a new day began during the job.
        public void ShowPaid(int payment)
        {
            if (payment == pay) return;
            pay = payment;
            payText.text = MoneyText.Gain(pay);
            PlacePayBill();
            ShowCounter();
        }

        void PlacePayBill()
        {
            float unit = layout.Unit;
            Box box = layout.Pay;
            float x = box.Right - payText.preferredWidth - (BillGap + PayBillWidth / 2f) * unit;
            AtPoint(payBill, PayBillWidth / BillArtWidth * unit, x, box.Y + box.H / 2f);
        }

        // A place gets whatever the sort has there now, and starts one place further back.
        void Refill(int place)
        {
            Piece piece = pieces[place];
            int at = sort.At(place);
            piece.Image.enabled = at >= 0;
            if (at < 0) return;
            piece.Image.sprite = prisonArt.Clothes(sort.KindOf(at));
            piece.Target = Middle(layout.Piece(place));
            piece.Position = Middle(layout.Piece(place + 1));
            piece.Gliding = true;
        }

        static Vector2 Middle(Box box) => new Vector2(box.X + box.W / 2f, box.Y + box.H / 2f);

        void ApplyPiece(int place)
        {
            Piece piece = pieces[place];
            bool lifted = place == held;
            float unit = (lifted ? LaundryLayout.HeldPieceUnit : LaundryLayout.BeltPieceUnit) * layout.Unit;
            AtPoint(piece.Image, unit, piece.Position.x, piece.Position.y);
            piece.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, lifted ? LaundryLayout.HeldTurnDegrees : 0f);
        }

        void ShowShirts()
        {
            for (int i = 0; i < LaundryLayout.Baskets; i++)
                for (int n = 0; n < LaundryLayout.BasketPieces; n++) shirts[i, n].enabled = counts[i] > n;
        }

        void ShowCounter()
        {
            sorted.text = sort.Done ? Strings.Get(Strings.Key.LaundryDone, MoneyText.Of(pay)) : Strings.Get(Strings.Key.LaundrySorted, sort.Sorted, sort.Total);
            Box bar = layout.Bar;
            bool any = BarShare > 0f;
            fill.gameObject.SetActive(any);
            fillLeft.gameObject.SetActive(any);
            fillRight.gameObject.SetActive(any);
            if (any) PlaceBar(fill, fillLeft, fillRight, new Box(bar.X, bar.Y, bar.W * BarShare, bar.H));
        }

        // A bar with round ends: a disc at each end and the rectangle between them, never shorter than the discs are wide.
        static void PlaceBar(Image body, Image left, Image right, Box bar)
        {
            float width = Mathf.Max(bar.W, bar.H);
            float between = width - bar.H;
            ShopUi.Place(body.rectTransform, new Box(bar.X + bar.H / 2f, bar.Y, between, bar.H));
            ShopUi.Place(left.rectTransform, new Box(bar.X, bar.Y, bar.H, bar.H));
            ShopUi.Place(right.rectTransform, new Box(bar.X + between, bar.Y, bar.H, bar.H));
        }

        void ShowSeconds()
        {
            int whole = (int)sort.Seconds;
            if (whole == shownSeconds) return;
            shownSeconds = whole;
            seconds.text = Strings.Get(Strings.Key.LaundrySeconds, whole);
        }

        // Done swaps the hint for the button that leaves.
        void ShowEnd()
        {
            hint.gameObject.SetActive(!sort.Done);
            OkButton.gameObject.SetActive(sort.Done);
        }

        // Called every frame while open; dt is already clamped.
        public void Step(float dt)
        {
            if (sort == null) return;
            sort.Tick(dt);
            ShowSeconds();
            float travel = view.prison.beltSpeed * layout.Unit * dt;
            for (int place = 0; place < pieces.Length; place++)
            {
                Piece piece = pieces[place];
                if (!piece.Gliding || place == held) continue;
                piece.Position = Vector2.MoveTowards(piece.Position, piece.Target, travel);
                piece.Gliding = piece.Position != piece.Target;
                ApplyPiece(place);
            }
        }

        // The place whose box holds the point, taken by a finger that holds nothing yet.
        public bool Grab(Vector2 at, int pointerId = 0)
        {
            if (sort == null || held != NoPlace) return false;
            for (int place = 0; place < pieces.Length; place++)
            {
                if (sort.At(place) < 0 || !Holds(layout.Piece(place), at)) continue;
                held = place;
                pointer = pointerId;
                pieces[place].Gliding = false;
                pieces[place].Position = at;
                pieces[place].Image.transform.SetAsLastSibling();
                ApplyPiece(place);
                Frame(layout.BasketAt(at.x, at.y));
                return true;
            }
            return false;
        }

        static bool Holds(Box box, Vector2 at) => at.x >= box.X && at.x <= box.Right && at.y >= box.Y && at.y <= box.Bottom;

        public void Drag(Vector2 at, int pointerId = 0)
        {
            if (held == NoPlace || pointerId != pointer) return;
            pieces[held].Position = at;
            ApplyPiece(held);
            Frame(layout.BasketAt(at.x, at.y));
        }

        public void Release(Vector2 at, int pointerId = 0)
        {
            if (held == NoPlace || pointerId != pointer) return;
            int place = held;
            held = NoPlace;
            pointer = NoPointer;
            Frame(NoBasket);
            int basket = layout.BasketAt(at.x, at.y);
            if (basket == NoBasket || !sort.Drop(place, (ClothesKind)basket))
            {
                SendBack(place);
                return;
            }
            counts[basket]++;
            for (int behind = place; behind < pieces.Length; behind++)
            {
                Refill(behind);
                ApplyPiece(behind);
            }
            ShowShirts();
            ShowCounter();
            ShowEnd();
            if (!sort.Done || finished) return;
            finished = true;
            Finished?.Invoke();
        }

        // The piece lets go where it is and glides home along the belt.
        void SendBack(int place)
        {
            Piece piece = pieces[place];
            piece.Target = Middle(layout.Piece(place));
            piece.Gliding = true;
            ApplyPiece(place);
        }

        // A finger lost, or the game paused, puts the piece back as if let go over nothing.
        public void DropHeld()
        {
            if (held == NoPlace) return;
            int place = held;
            held = NoPlace;
            pointer = NoPointer;
            Frame(NoBasket);
            SendBack(place);
        }

        // The dashed box stands round the basket the held piece would drop into, and nowhere else.
        void Frame(int basket)
        {
            if (basket == framed) return;
            framed = basket;
            if (basket == NoBasket)
            {
                frame.gameObject.SetActive(false);
                return;
            }
            ShopUi.Place(frame.rectTransform, layout.BasketFrame(basket));
            frame.gameObject.SetActive(true);
        }

        public void OnPointerDown(PointerEventData eventData) => Grab(ToLayout(eventData), eventData.pointerId);

        public void OnDrag(PointerEventData eventData) => Drag(ToLayout(eventData), eventData.pointerId);

        public void OnPointerUp(PointerEventData eventData) => Release(ToLayout(eventData), eventData.pointerId);

        Vector2 ToLayout(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Rect rect = content.rect;
            return new Vector2(local.x - rect.xMin, rect.yMax - local.y);
        }
    }
}
