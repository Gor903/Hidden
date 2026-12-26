using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The eight jobs and what the next one pays; like the kit screen it builds its own children.
    public sealed class JobsScreen : MonoBehaviour
    {
        const float BackIconUnits = 24f;
        // Bill widths and gaps are the concept's pixels.
        const float BalanceBillWidth = 82f;
        const float BillGap = 14f;
        const float BillArtWidth = 38f;
        const float BillArtHeight = 24f;

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] PrisonArtSet prisonArt;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        sealed class Card
        {
            public JobDef Def;
            public Image Frame, Icon, Bill, WorkFace;
            public Text Name, Info, Pay, Work;
            public Button Button;
        }

        PlayerSave save;
        IDaySource days;
        ViewConfig view;
        JobsLayout layout;
        RectTransform content;
        Vector2 laidOut;
        int returnedFrame = -1;
        Card[] cards = new Card[0];
        Image header, backIcon, balanceBill;
        Text title, balance, sub;

        public event Action<string> WorkRequested;
        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public string BalanceText => balance.text;
        public string SubText => sub.text;

        public Button WorkButton(string job) => CardOf(job).Button;
        public string WorkText(string job) => CardOf(job).Work.text;
        public Text WorkLabel(string job) => CardOf(job).Work;
        public string PayText(string job) => CardOf(job).Pay.text;
        public string NameText(string job) => CardOf(job).Name.text;

        Card CardOf(string job)
        {
            foreach (Card card in cards)
                if (card.Def.Id == job) return card;
            throw new ArgumentOutOfRangeException(nameof(job), job, "No such job.");
        }

        public void Bind(PlayerSave playerSave, IDaySource daySource)
        {
            if (save != null) save.Changed -= Refresh;
            ViewUtil.DiscardChildren(transform);
            save = playerSave;
            days = daySource;
            view = config.view;
            Build();
            save.Changed += Refresh;
        }

        void OnDestroy()
        {
            if (save != null) save.Changed -= Refresh;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Relayout();
        }

        public void Return()
        {
            returnedFrame = Time.frameCount;
            Open();
        }

        // Goes without telling anyone, for a job that opens over the list and leaves it waiting.
        public void Hide() => gameObject.SetActive(false);

        public void Close()
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Update()
        {
            // The press that left a job over this list must not close it too.
            if (Time.frameCount != returnedFrame && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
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
            // Swallows every touch the screen itself does not use, so none reaches the prison behind.
            background.raycastTarget = true;
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            header = ShopUi.Picture(content, "Header", square, view.topBar);
            Image back = ShopUi.Picture(content, "Back", square, Color.clear);
            BackButton = ShopUi.Press(back, Close);
            backIcon = ShopUi.Picture(back.transform, "Icon", art.ui_back, view.text);
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.Jobs));
            ShopUi.ShrinkToFit(title);
            balance = ShopUi.Words(content, "Balance", font, view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);
            sub = ShopUi.Words(content, "Sub", font, view.shop.muted, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(sub);

            cards = new Card[JobCatalogue.All.Count];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(JobCatalogue.All[i]);
        }

        Card BuildCard(JobDef def)
        {
            var card = new Card { Def = def, Frame = ShopUi.Picture(content, def.Id, square, view.wallFront) };
            Transform root = card.Frame.transform;
            card.Icon = ShopUi.Picture(root, "Icon", prisonArt.Job(def.Id), def.Ready ? Color.white : new Color(1f, 1f, 1f, view.kit.unlitAlpha));
            card.Name = ShopUi.Words(root, "Name", font, def.Ready ? view.text : view.shop.muted, TextAnchor.MiddleCenter, Strings.Get(def.NameKey));
            ShopUi.ShrinkToFit(card.Name);
            card.Info = ShopUi.Words(root, "Info", font, view.shop.muted, TextAnchor.MiddleCenter, Strings.Get(def.InfoKey));
            ShopUi.ShrinkToFit(card.Info);
            card.Bill = ShopUi.Picture(root, "Bill", art.ui_bill, Color.white);
            card.Pay = ShopUi.Words(root, "Pay", font, view.kit.money, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(card.Pay);
            card.WorkFace = ShopUi.Picture(root, "Work", square, def.Ready ? view.button : view.wall);
            card.Button = ShopUi.Press(card.WorkFace, () => WorkRequested?.Invoke(def.Id));
            card.Button.interactable = def.Ready;
            card.Work = ShopUi.Words(card.WorkFace.transform, "Label", font, def.Ready ? view.buttonText : view.shop.muted, TextAnchor.MiddleCenter,
                Strings.Get(def.Ready ? Strings.Key.Work : Strings.Key.ComingSoon));
            return card;
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = new JobsLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;

            // The header's colour goes on above the safe area, up behind a cutout.
            float above = ((RectTransform)transform).rect.height;
            ShopUi.Place(header.rectTransform, new Box(0f, -above, layout.Header.W, above + layout.Header.H));
            Box tap = layout.BackTap;
            Box icon = layout.BackIcon;
            ShopUi.Place((RectTransform)BackButton.transform, tap);
            ShopUi.Fit(backIcon, icon.W / BackIconUnits, icon.X + icon.W / 2f - tap.X - tap.W / 2f, tap.Y + tap.H / 2f - icon.Y - icon.H / 2f);
            ShopUi.Place(title, layout.Title, JobsLayout.TitleFont * unit);
            ShopUi.Place(balance, layout.Balance, JobsLayout.BalanceFont * unit);
            ShopUi.Place(sub, layout.Sub, JobsLayout.SubFont * unit);
            for (int i = 0; i < cards.Length; i++) PlaceCard(cards[i], layout.Card(i));
            Refresh();
        }

        void PlaceCard(Card card, Box box)
        {
            float unit = layout.Unit;
            ShopUi.Place(card.Frame.rectTransform, box);
            Box picture = layout.Icon;
            ShopUi.Fit(card.Icon, picture.W / JobsLayout.IconArtUnits, picture.X + picture.W / 2f - box.W / 2f, box.H / 2f - picture.Y - picture.H / 2f);
            ShopUi.Place(card.Name, layout.Name, JobsLayout.NameFont * unit);
            ShopUi.Place(card.Info, layout.Info, JobsLayout.InfoFont * unit);
            ShopUi.Place((RectTransform)card.Button.transform, layout.Work);
            Box label = layout.WorkLabel;
            ShopUi.Place(card.Work.rectTransform, label);
            ShopUi.FitLine(card.Work, JobsLayout.WorkFont * unit, JobsLayout.WorkFont * unit / 2f);

            // The bill and the amount stand at the left of the pay box.
            Box pay = layout.Pay;
            float billHeight = JobsLayout.BillHeight * unit;
            float billWidth = billHeight * BillArtWidth / BillArtHeight;
            float gap = JobsLayout.BillGap * unit;
            ShopUi.Fit(card.Bill, billHeight / BillArtHeight, pay.X + billWidth / 2f - box.W / 2f, box.H / 2f - pay.Y - pay.H / 2f);
            ShopUi.Place(card.Pay, new Box(pay.X + billWidth + gap, pay.Y, pay.W - billWidth - gap, pay.H), JobsLayout.PayFont * unit);
        }

        // The pay changes with every job that is paid, and the balance with it.
        void Refresh()
        {
            if (!IsOpen || layout == null) return;
            balance.text = MoneyText.Of(save.Money);
            Box box = layout.Balance;
            Rect parent = ((RectTransform)balanceBill.transform.parent).rect;
            float x = box.Right - balance.preferredWidth - (BillGap + BalanceBillWidth / 2f) * layout.Unit;
            ShopUi.Fit(balanceBill, BalanceBillWidth / BillArtWidth * layout.Unit, x - parent.width / 2f, parent.height / 2f - (box.Y + box.H / 2f));
            sub.text = Strings.Get(days.Today.HasValue ? Strings.Key.JobsSubDay : Strings.Key.JobsSub, save.Economy.jobsAtFullPayPerDay);
            foreach (Card card in cards) card.Pay.text = MoneyText.Of(save.JobPay(card.Def.Id));
        }
    }
}
