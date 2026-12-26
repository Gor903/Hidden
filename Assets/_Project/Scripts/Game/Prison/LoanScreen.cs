using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A prisoner who wants to borrow: what the player noticed about him, three amounts to pick from, and two answers.
    public sealed class LoanScreen : TalkScreen
    {
        sealed class ClueRow
        {
            public Image Frame, Dot;
            public Text Words;
        }

        sealed class Card
        {
            public Image Frame, Inside, Bill;
            public Text Amount;
            public Button Press;
        }

        Image window, prop, lendFace, lendBillLeft, lendBillRight, refuseFace;
        Text noticed, lendLabel, lendAmount, lendBack, refuseLabel;
        readonly ClueRow[] clues = new ClueRow[Offer.ClueCount];
        readonly Card[] cards = new Card[LoanDef.Cards];
        int[] amounts;
        int selected;
        // What the wallet held when the screen opened, which is what the cards are judged by.
        int money;

        public event Action<int> Lent;
        public event Action Refused;

        public Button LendButton { get; private set; }
        public Button RefuseButton { get; private set; }
        public int SelectedAmount => amounts[selected];
        public string NoticedText => noticed.text;
        public string LendText => lendBack.gameObject.activeSelf ? lendLabel.text + " " + lendAmount.text + " " + lendBack.text : lendLabel.text;

        public Button CardButton(int i) => cards[i].Press;
        public Color CardColor(int i) => cards[i].Amount.color;
        public string ClueText(int i) => clues[i].Words.text;
        public Color DotColor(int i) => clues[i].Dot.color;

        LoanLayout Own => (LoanLayout)layout;

        protected override TalkLayout NewLayout(float width, float height) => new LoanLayout(width, height);

        protected override FigurePicture.ArmTurns Arms => new FigurePicture.ArmTurns(LoanLayout.NearTurn, LoanLayout.FarTurn);

        public void Open(int prisoner, Offer offer)
        {
            amounts = save.Economy.loan.amounts;
            money = save.Money;
            selected = FirstChoice();
            prop.sprite = prisonArt.inmates[prisoner - 1].prop;
            for (int i = 0; i < clues.Length; i++)
            {
                Clue clue = offer.Clues[i];
                clues[i].Words.text = clue.Text;
                clues[i].Dot.color = clue.Bad ? view.alert : view.button;
            }
            OpenFor(prisoner);
        }

        // The middle amount, or the largest he can afford below it, or the smallest when he can afford none.
        int FirstChoice()
        {
            for (int i = amounts.Length / 2; i > 0; i--)
                if (amounts[i] <= money) return i;
            return 0;
        }

        protected override void BuildStage()
        {
            window = ShopUi.Picture(content, "Window", art.stage_window, Color.white);
            prop = ShopUi.Picture(content, "Prop", null, Color.white);
        }

        protected override void BuildOwn()
        {
            noticed = Words(content, "Noticed", view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.LoanNoticed));
            for (int i = 0; i < clues.Length; i++)
            {
                var clue = new ClueRow { Frame = ShopUi.Picture(content, "Clue" + i, square, view.wallFront) };
                clue.Dot = ShopUi.Picture(clue.Frame.transform, "Dot", art.ui_disc, view.button);
                clue.Words = Words(clue.Frame.transform, "ClueText", view.text, TextAnchor.MiddleLeft);
                clues[i] = clue;
            }
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(i);

            lendFace = ShopUi.Picture(content, "Lend", square, view.button);
            LendButton = ShopUi.Press(lendFace, PressLend);
            lendLabel = Words(lendFace.transform, "LendLabel", view.buttonText, TextAnchor.MiddleCenter);
            lendBillLeft = ShopUi.Picture(lendFace.transform, "LendBill", art.ui_bill, Color.white);
            lendAmount = Words(lendFace.transform, "LendAmount", view.buttonText, TextAnchor.MiddleCenter);
            lendBillRight = ShopUi.Picture(lendFace.transform, "BackBill", art.ui_bill, Color.white);
            lendBack = Words(lendFace.transform, "LendBack", view.buttonText, TextAnchor.MiddleCenter);
            refuseFace = ShopUi.Picture(content, "Refuse", square, view.wall);
            RefuseButton = ShopUi.Press(refuseFace, () => Refused?.Invoke());
            refuseLabel = Words(refuseFace.transform, "RefuseLabel", view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.LoanNo));
        }

        Card BuildCard(int i)
        {
            var card = new Card { Frame = ShopUi.Picture(content, "Card" + i, square, view.wallFront) };
            card.Press = ShopUi.Press(card.Frame, () => Choose(i));
            card.Inside = ShopUi.Picture(card.Frame.transform, "Inside", square, view.wallFront);
            card.Bill = ShopUi.Picture(card.Frame.transform, "Bill", art.ui_bill, Color.white);
            card.Amount = Words(card.Frame.transform, "Amount", view.kit.money, TextAnchor.MiddleRight);
            return card;
        }

        protected override void PlaceOwn()
        {
            LoanLayout own = Own;
            float unit = layout.Unit;
            PlaceAt(window, own.Window, TalkLayout.WindowUnit * unit);
            PlaceAt(prop, own.Prop, LoanLayout.PropUnit * unit);

            ShopUi.Place(noticed, own.Noticed, LoanLayout.NoticedFont * unit);
            for (int i = 0; i < clues.Length; i++)
            {
                ShopUi.Place(clues[i].Frame.rectTransform, own.Clue(i));
                ShopUi.Place(clues[i].Dot.rectTransform, own.ClueDot);
                ShopUi.Place(clues[i].Words, own.ClueText, LoanLayout.ClueFont * unit);
            }
            ShopUi.Place(lendFace.rectTransform, own.Lend);
            ShopUi.Place(refuseFace.rectTransform, own.Refuse);
            ShopUi.Place(refuseLabel, new Box(0f, 0f, own.Refuse.W, own.Refuse.H), TalkLayout.ButtonFont * unit);
            Refresh();
        }

        void Choose(int i)
        {
            if (i == selected || amounts[i] > money) return;
            selected = i;
            Refresh();
        }

        void PressLend()
        {
            if (money >= amounts[0]) Lent?.Invoke(amounts[selected]);
        }

        // The words, the cards and the button follow the chosen amount.
        void Refresh()
        {
            int amount = amounts[selected];
            Say(Strings.Get(Strings.Key.LoanAsk, MoneyText.Of(amount), save.Economy.loan.finishes, MoneyText.Of(save.BackFor(room, amount))));
            for (int i = 0; i < cards.Length; i++) ShowCard(cards[i], i);
            ShowLend(amount);
        }

        void ShowCard(Card card, int i)
        {
            bool affordable = amounts[i] <= money;
            bool chosen = affordable && i == selected;
            card.Frame.color = chosen ? view.button : view.wallFront;
            card.Inside.enabled = chosen;
            card.Press.interactable = affordable;
            Color words = affordable ? view.kit.money : Faded(view.shop.muted);
            card.Amount.color = words;
            card.Bill.color = affordable ? Color.white : Faded(Color.white);
            card.Amount.text = MoneyText.Of(amounts[i]);

            Box box = Own.Card(i);
            ShopUi.Place(card.Frame.rectTransform, box);
            ShopUi.Place(card.Inside.rectTransform, Own.CardInside);
            ShopUi.Place(card.Amount, new Box(0f, 0f, box.W, box.H), LoanLayout.AmountFont * layout.Unit);
            // The bill and the amount stand in one row, centred together.
            float row = BillWidth(LoanLayout.AmountBillHeight) + Gap + Measured(card.Amount);
            PlaceMoney(card.Bill, card.Amount, new Box(0f, 0f, (box.W + row) / 2f, box.H), LoanLayout.AmountBillHeight, LoanLayout.AmountFont);
        }

        void ShowLend(int amount)
        {
            float unit = layout.Unit;
            bool able = money >= amounts[0];
            Box face = Own.Lend;
            var whole = new Box(0f, 0f, face.W, face.H);
            float font = TalkLayout.ButtonFont * unit;
            lendFace.color = able ? view.button : view.wall;
            LendButton.interactable = able;
            lendLabel.color = able ? view.buttonText : view.shop.muted;
            lendBillLeft.gameObject.SetActive(able);
            lendAmount.gameObject.SetActive(able);
            lendBillRight.gameObject.SetActive(able);
            lendBack.gameObject.SetActive(able);
            if (!able)
            {
                lendLabel.text = Strings.Get(Strings.Key.LoanShort, MoneyText.Of(amounts[0]));
                ShopUi.Place(lendLabel, whole, font);
                return;
            }

            lendLabel.text = Strings.Get(Strings.Key.LoanLend);
            lendAmount.text = Strings.Get(Strings.Key.LoanGetBack, MoneyText.Of(amount));
            lendBack.text = MoneyText.Of(save.BackFor(room, amount));
            ShopUi.Place(lendLabel, whole, font);
            ShopUi.Place(lendAmount, whole, font);
            ShopUi.Place(lendBack, whole, font);
            // Word, bill, words, bill and amount stand in one row, centred together.
            float gap = LoanLayout.LendGap * unit;
            float bill = BillWidth(LoanLayout.LendBillHeight);
            float labelWidth = Measured(lendLabel);
            float amountWidth = Measured(lendAmount);
            float backWidth = Measured(lendBack);
            float x = (face.W - (labelWidth + gap + bill + gap + amountWidth + gap + bill + gap + backWidth)) / 2f;
            ShopUi.Place(lendLabel, new Box(x, 0f, labelWidth, face.H), font);
            x += labelWidth + gap;
            PlaceBill(lendBillLeft, LoanLayout.LendBillHeight, x + bill / 2f, face.H / 2f);
            x += bill + gap;
            ShopUi.Place(lendAmount, new Box(x, 0f, amountWidth, face.H), font);
            x += amountWidth + gap;
            PlaceBill(lendBillRight, LoanLayout.LendBillHeight, x + bill / 2f, face.H / 2f);
            x += bill + gap;
            ShopUi.Place(lendBack, new Box(x, 0f, backWidth, face.H), font);
        }

        Color Faded(Color color) => new Color(color.r, color.g, color.b, color.a * view.kit.unlitAlpha);
    }
}
