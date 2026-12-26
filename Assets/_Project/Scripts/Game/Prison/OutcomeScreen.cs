using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A prisoner who pays: for the thing he missed, for what he borrowed, or not at all.
    public sealed class OutcomeScreen : TalkScreen
    {
        Image billInHand, gainBill, okFace;
        Text gain, note, okLabel;
        float okLeft;
        FigurePicture.ArmTurns arms = new FigurePicture.ArmTurns(OutcomeLayout.PaidNearTurn, OutcomeLayout.FarTurn);

        public Button OkButton { get; private set; }
        public string GainText => gain.text;
        public Color GainColor => gain.color;
        public bool BillInHandShown => billInHand.enabled;
        public bool NoteShown => note.gameObject.activeSelf;
        public string NoteText => note.text;
        public string OkText => okLabel.text;

        OutcomeLayout Own => (OutcomeLayout)layout;

        protected override TalkLayout NewLayout(float width, float height) => new OutcomeLayout(width, height);

        protected override FigurePicture.ArmTurns Arms => arms;

        public void ShowThanks(int prisoner, string thing, int pay) =>
            Show(prisoner, false, MoneyText.Gain(pay), view.kit.money, Strings.Get(Strings.Key.HelpThanks, ThingCatalogue.Name(thing), MoneyText.Of(pay)));

        public void ShowEnd(LoanEnd end)
        {
            if (end.Paid) Show(end.Room, false, MoneyText.Gain(end.Amount), view.kit.money, Strings.Get(Strings.Key.LoanPaid, MoneyText.Of(end.Amount)));
            else Show(end.Room, true, MoneyText.Loss(end.Amount), view.prison.loss, Strings.Get(Strings.Key.LoanLied));
        }

        void Show(int prisoner, bool lied, string change, Color changeColor, string words)
        {
            PrisonViewConfig prison = view.prison;
            arms = new FigurePicture.ArmTurns(lied ? OutcomeLayout.LiedNearTurn : OutcomeLayout.PaidNearTurn, OutcomeLayout.FarTurn);
            if (lied) Paint(prison.liarWall, prison.liarFloor, prison.liarFloor);
            else Paint(view.shop.stageWall, view.wallFront, view.shop.stageFloor);
            billInHand.enabled = !lied;
            note.gameObject.SetActive(lied);
            gain.text = change;
            gain.color = changeColor;
            OpenFor(prisoner);
            Say(words);
            okLeft = prison.outcomeOkSeconds;
            OkButton.interactable = false;
        }

        public override void Step(float dt)
        {
            if (okLeft <= 0f) return;
            okLeft -= dt;
            if (okLeft <= 0f) OkButton.interactable = true;
        }

        // His cell shows only himself, so there is nothing behind him.
        protected override void BuildStage()
        {
        }

        protected override void BuildOwn()
        {
            billInHand = ShopUi.Picture(content, "BillInHand", art.ui_bill, Color.white);
            gainBill = ShopUi.Picture(content, "GainBill", art.ui_bill, Color.white);
            gain = Words(content, "Gain", view.kit.money, TextAnchor.MiddleRight);
            note = Words(content, "Note", view.shop.muted, TextAnchor.UpperCenter, Strings.Get(Strings.Key.LoanLiedNote));
            okFace = ShopUi.Picture(content, "Ok", square, view.button);
            OkButton = ShopUi.Press(okFace, Leave);
            okLabel = Words(okFace.transform, "OkLabel", view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.Ok));
        }

        protected override void PlaceOwn()
        {
            OutcomeLayout own = Own;
            float unit = layout.Unit;
            PlaceAt(billInHand, own.Bill, OutcomeLayout.BillUnit * unit);
            billInHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, OutcomeLayout.BillTurn);
            PlaceMoney(gainBill, gain, own.Gain, OutcomeLayout.GainBillHeight, OutcomeLayout.GainFont);
            ShopUi.Place(note, own.Note, OutcomeLayout.NoteFont * unit);
            ShopUi.Place(okFace.rectTransform, own.Ok);
            ShopUi.Place(okLabel, new Box(0f, 0f, own.Ok.W, own.Ok.H), TalkLayout.ButtonFont * unit);
        }
    }
}
