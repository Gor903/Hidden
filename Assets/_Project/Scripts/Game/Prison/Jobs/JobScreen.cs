using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // What every job's screen shares: the header, counter, clock, bar and end button, and the one finger that plays; the game itself is the subclass's.
    public abstract class JobScreen : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float BackIconUnits = 24f;
        // Bill widths and gaps are the concept's pixels.
        const float PayBillWidth = 82f;
        const float BillGap = 14f;
        const float BillArtWidth = 38f;
        const int NoPointer = -1;

        [SerializeField] protected HiddenConfig config;
        [SerializeField] protected ShopArtSet art;
        [SerializeField] protected PrisonArtSet prisonArt;
        [SerializeField] protected JobArtSet jobArt;
        [SerializeField] protected Sprite square;
        [SerializeField] protected Font font;

        protected ViewConfig view;
        protected RectTransform content;
        JobLayout frameLayout;
        Vector2 laidOut;
        bool built;
        int pay;
        int pointer = NoPointer;
        int shownSeconds = -1;
        int shownCount;
        bool ended;
        Image header, backIcon, payBill, wall, ledge, track, fill, trackLeft, trackRight, fillLeft, fillRight;
        Text title, payText, count, seconds, hint, okLabel;

        // Everything is done; the pay is made now and not on the button.
        public event Action Finished;
        // Time ran out and he wants another try.
        public event Action Again;
        public event Action<bool> Left;

        // Its id in the job catalogue.
        public abstract string Job { get; }
        public abstract JobTask Running { get; }

        public bool IsOpen => gameObject.activeSelf;
        public bool IsHolding { get; private set; }
        public Button BackButton { get; private set; }
        public Button OkButton { get; private set; }
        public string CountText => count.text;
        public string SecondsText => seconds.text;
        public string OkText => okLabel.text;
        public bool HintVisible => hint.gameObject.activeSelf;
        public float BarShare => Running == null ? 0f : (float)Running.Count / Running.Total;

        // Text keys: the counter takes what is done and the total, the hint takes the total, the end takes the pay.
        protected abstract string CountKey { get; }
        protected abstract string HintKey { get; }
        protected abstract string DoneKey { get; }

        protected float Unit => frameLayout.Unit;

        protected abstract void SetTask(JobTask task);

        protected abstract JobLayout NewLayout(float width, float height);

        // Makes the game's own pictures, over the wall and under the hint.
        protected abstract void BuildGame();

        // Puts what never moves in its place for a new screen size.
        protected abstract void PlaceGame();

        // Shows everything the task says from scratch, at rest.
        protected abstract void ShowGame();

        protected virtual void Animate(float dt)
        {
        }

        // A finger comes down: true when it now holds something, which then follows it.
        protected abstract bool Take(Vector2 at);

        protected virtual void Carry(Vector2 at)
        {
        }

        protected virtual void Drop(Vector2 at)
        {
        }

        // The finger was lost: whatever it held goes back.
        protected virtual void LetGo()
        {
        }

        // Nothing is made until the job is first opened, since most visits home open none.
        public void Bind()
        {
            ViewUtil.DiscardChildren(transform);
            view = config.view;
            SetTask(null);
            IsHolding = false;
            built = false;
        }

        public void Open(JobTask task, int payment)
        {
            if (!built) Build();
            built = true;
            IsHolding = false;
            SetTask(task);
            pay = payment;
            ended = task.Over;
            pointer = NoPointer;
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
            Hide();
            Left?.Invoke(Running != null && Running.Done);
        }

        void Press()
        {
            if (Running.TimeUp) Again?.Invoke();
            else Close();
        }

        protected void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            Refit();
            Step(Mathf.Min(Time.deltaTime, config.stealth.move.maxTick));
        }

        protected void OnApplicationFocus(bool focus)
        {
            if (!focus) DropHeld();
        }

        protected void OnApplicationPause(bool paused)
        {
            if (paused) DropHeld();
        }

        void Build()
        {
            Image background = ShopUi.Picture(transform, "Background", square, view.background);
            ShopUi.Stretch(background.rectTransform);
            // The game is played on this; it also swallows every touch the screen does not use.
            background.raycastTarget = true;
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, view.topBar);
            wall = ShopUi.Picture(content, "Wall", square, view.prison.laundryWall);
            ledge = ShopUi.Picture(content, "Ledge", square, view.wallFront);

            Image back = ShopUi.Picture(content, "Back", square, Color.clear);
            BackButton = ShopUi.Press(back, Close);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            JobCatalogue.TryGet(Job, out JobDef def);
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(def.NameKey));
            ShopUi.ShrinkToFit(title);
            payText = ShopUi.Words(content, "Pay", font, view.kit.money, TextAnchor.MiddleRight);
            ShopUi.ShrinkToFit(payText);
            payBill = ShopUi.Picture(content, "PayBill", art.ui_bill, Color.white);
            count = ShopUi.Words(content, "Sorted", font, view.text, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(count);
            seconds = ShopUi.Words(content, "Seconds", font, view.text, TextAnchor.MiddleRight);
            track = ShopUi.Picture(content, "Track", square, view.background);
            trackLeft = ShopUi.Picture(content, "TrackCapLeft", art.ui_disc, view.background);
            trackRight = ShopUi.Picture(content, "TrackCapRight", art.ui_disc, view.background);
            fill = ShopUi.Picture(content, "Fill", square, view.prison.barFill);
            fillLeft = ShopUi.Picture(content, "FillCapLeft", art.ui_disc, view.prison.barFill);
            fillRight = ShopUi.Picture(content, "FillCapRight", art.ui_disc, view.prison.barFill);

            BuildGame();

            hint = ShopUi.Words(content, "Hint", font, view.shop.muted, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(hint);
            Image ok = ShopUi.Picture(content, "Ok", square, view.button);
            OkButton = ShopUi.Press(ok, Press);
            okLabel = ShopUi.Words(ok.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter);
            ShopUi.Stretch(okLabel.rectTransform);
            ShopUi.ShrinkToFit(okLabel);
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
            JobLayout layout = frameLayout = NewLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box icon = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, icon.W / BackIconUnits, icon.X + icon.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - icon.Y - icon.H / 2f);
            ShopUi.Place(title, layout.Title, JobLayout.TitleFont * unit);
            ShopUi.Place(payText, layout.Pay, JobLayout.PayFont * unit);
            ShopUi.Place(count, layout.Count, JobLayout.CountFont * unit);
            ShopUi.Place(seconds, layout.Seconds, JobLayout.CountFont * unit);
            ShopUi.Place(hint, layout.Hint, JobLayout.HintFont * unit);
            PlaceBar(track, trackLeft, trackRight, layout.Bar);
            ShopUi.Place(wall.rectTransform, layout.Wall);
            ShopUi.Place(ledge.rectTransform, layout.Ledge);
            ShopUi.Place((RectTransform)OkButton.transform, layout.Finish);
            okLabel.fontSize = okLabel.resizeTextMaxSize = Mathf.RoundToInt(JobLayout.ButtonFont * unit);
            okLabel.resizeTextMinSize = okLabel.fontSize / 2;

            PlaceGame();
            if (Running != null) ShowAll();
        }

        void ShowAll()
        {
            ShowGame();
            ShowCounter();
            shownSeconds = -1;
            ShowSeconds();
            payText.text = MoneyText.Gain(pay);
            PlacePayBill();
            hint.text = Strings.Get(HintKey, Running.Total);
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
            Box box = frameLayout.Pay;
            float x = box.Right - payText.preferredWidth - (BillGap + PayBillWidth / 2f) * Unit;
            AtPoint(payBill, PayBillWidth / BillArtWidth * Unit, new Vector2(x, box.Y + box.H / 2f));
        }

        void ShowCounter()
        {
            shownCount = Running.Count;
            count.text = Running.Done ? Strings.Get(DoneKey, MoneyText.Of(pay))
                : Running.TimeUp ? Strings.Get(Strings.Key.JobTimeUp) : Strings.Get(CountKey, Running.Count, Running.Total);
            Box bar = frameLayout.Bar;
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
            int whole = Running.ClockSeconds;
            if (whole == shownSeconds) return;
            shownSeconds = whole;
            seconds.text = Strings.Get(Strings.Key.LaundrySeconds, whole);
        }

        // The end swaps the hint for the button that leaves, or tries again.
        void ShowEnd()
        {
            hint.gameObject.SetActive(!Running.Over);
            OkButton.gameObject.SetActive(Running.Over);
            okLabel.text = Strings.Get(Running.TimeUp ? Strings.Key.TryAgain : Strings.Key.Ok);
        }

        // Called every frame while open; dt is already clamped.
        public void Step(float dt)
        {
            if (Running == null) return;
            Running.Tick(dt);
            ShowSeconds();
            Animate(dt);
            Follow();
        }

        // After anything that can change the task: the counter follows it, and its end is told once.
        void Follow()
        {
            if (Running.Count != shownCount) ShowCounter();
            if (!Running.Over || ended) return;
            ended = true;
            DropHeld();
            ShowCounter();
            ShowEnd();
            if (Running.Done) Finished?.Invoke();
        }

        // True when the finger now holds something; a tap that only presses something returns false.
        public bool Grab(Vector2 at, int pointerId = 0)
        {
            if (Running == null || Running.Over || IsHolding) return false;
            // Held while it is taken, so what it picks up is already drawn lifted.
            IsHolding = true;
            if (Take(at)) pointer = pointerId;
            else IsHolding = false;
            Follow();
            return IsHolding;
        }

        public void Drag(Vector2 at, int pointerId = 0)
        {
            if (!IsHolding || pointerId != pointer) return;
            Carry(at);
            Follow();
        }

        public void Release(Vector2 at, int pointerId = 0)
        {
            if (!IsHolding || pointerId != pointer) return;
            IsHolding = false;
            pointer = NoPointer;
            Drop(at);
            Follow();
        }

        // A finger lost, or the game paused, puts everything back as if let go over nothing.
        public void DropHeld()
        {
            if (!IsHolding) return;
            IsHolding = false;
            pointer = NoPointer;
            LetGo();
        }

        // A sprite's own pivot on a point of the layout.
        protected void AtPoint(Image image, float unit, Vector2 at) => ShopUi.Fit(image, unit, at.x - laidOut.x / 2f, laidOut.y / 2f - at.y);

        // Words on a thing that moves with it; the place is a share of the picture, from its lower left corner.
        protected Text Written(Image on, Rect place)
        {
            Text text = ShopUi.Words(on.transform, "Words", font, view.background, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = place.min;
            text.rectTransform.anchorMax = place.max;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            ShopUi.ShrinkToFit(text);
            return text;
        }

        // The size of such words, which have no box of their own in the layout.
        protected void Sized(Text text, float fontSize)
        {
            text.fontSize = text.resizeTextMaxSize = Mathf.RoundToInt(fontSize * Unit);
            text.resizeTextMinSize = text.fontSize / 2;
        }

        // From the screen's pixels to the rules' own, which are the concept's.
        protected Vec2 ToTask(Vector2 way) => new Vec2(way.x / Unit, way.y / Unit);

        // A spot being rubbed off gets smaller, so what is left of it needs no colour to be seen.
        protected void ShowSpot(Image image, RubSpots spots, int i, float artRadius, Vector2 origin)
        {
            float left = spots.Left(i);
            image.enabled = left > 0f;
            if (left <= 0f) return;
            Vec2 at = spots.At(i);
            AtPoint(image, spots.Radius(i) / artRadius * Mathf.Lerp(view.prison.smallestSpot, 1f, left) * Unit, origin + new Vector2(at.X, at.Y) * Unit);
        }

        protected static Vector2 Middle(Box box) => new Vector2(box.X + box.W / 2f, box.Y + box.H / 2f);

        protected static bool Holds(Box box, Vector2 at) => at.x >= box.X && at.x <= box.Right && at.y >= box.Y && at.y <= box.Bottom;

        // How far something let go glides in that time.
        protected float Travel(float dt) => view.prison.beltSpeed * Unit * dt;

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

    // The same with the job's own rules and layout, so no subclass casts.
    public abstract class JobScreen<TTask, TLayout> : JobScreen where TTask : JobTask where TLayout : JobLayout
    {
        protected TTask Task { get; private set; }
        public TLayout Layout { get; private set; }
        public sealed override JobTask Running => Task;

        protected sealed override void SetTask(JobTask task) => Task = (TTask)task;

        protected sealed override JobLayout NewLayout(float width, float height) => Layout = MakeLayout(width, height);

        protected abstract TLayout MakeLayout(float width, float height);
    }
}
