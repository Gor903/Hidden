using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A prisoner who misses something: his cell, what he asks, what bringing it pays, and two answers.
    public sealed class HelpScreen : TalkScreen
    {
        Image window, tableTop, table, prop, findFrame, findIcon, payFrame, payBill, takeFace, laterFace;
        Text findText, paysText, payAmount, takeLabel, laterLabel;

        public event Action Taken;

        public Button TakeButton { get; private set; }
        public Button LaterButton { get; private set; }
        public string FindText => findText.text;
        public string PaysText => paysText.text;
        public string PayText => payAmount.text;
        public string TakeText => takeLabel.text;
        public string LaterText => laterLabel.text;
        public string FindIconName => findIcon.sprite.name;

        HelpLayout Own => (HelpLayout)layout;

        protected override TalkLayout NewLayout(float width, float height) => new HelpLayout(width, height);

        protected override FigurePicture.ArmTurns Arms => new FigurePicture.ArmTurns(HelpLayout.NearTurn, HelpLayout.FarTurn);

        public void Open(int prisoner, Offer offer, int levelNumber)
        {
            string thing = ThingCatalogue.Name(offer.Thing);
            string who = Roster.Name(prisoner);
            prop.sprite = prisonArt.inmates[prisoner - 1].prop;
            findIcon.sprite = prisonArt.Thing(offer.Thing);
            findText.text = Strings.Get(Strings.Key.HelpFind, thing, levelNumber);
            paysText.text = Strings.Get(Strings.Key.HelpPays, who);
            payAmount.text = MoneyText.Of(offer.Pay);
            OpenFor(prisoner);
            Say(Strings.Get(Strings.Key.HelpAsk, thing, levelNumber));
        }

        protected override void BuildStage()
        {
            window = ShopUi.Picture(content, "Window", art.stage_window, Color.white);
            tableTop = ShopUi.Picture(content, "TableTop", square, view.crate);
            table = ShopUi.Picture(content, "Table", square, view.crateFront);
            prop = ShopUi.Picture(content, "Prop", null, Color.white);
        }

        protected override void BuildOwn()
        {
            findFrame = ShopUi.Picture(content, "Find", square, view.wallFront);
            findIcon = ShopUi.Picture(findFrame.transform, "FindIcon", null, Color.white);
            findText = Words(findFrame.transform, "FindText", view.text, TextAnchor.MiddleLeft);
            payFrame = ShopUi.Picture(content, "Pay", square, view.wallFront);
            paysText = Words(payFrame.transform, "PaysText", view.text, TextAnchor.MiddleLeft);
            payBill = ShopUi.Picture(payFrame.transform, "PayBill", art.ui_bill, Color.white);
            payAmount = Words(payFrame.transform, "PayAmount", view.kit.money, TextAnchor.MiddleRight);

            takeFace = ShopUi.Picture(content, "Take", square, view.button);
            TakeButton = ShopUi.Press(takeFace, () => Taken?.Invoke());
            takeLabel = Words(takeFace.transform, "TakeLabel", view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.HelpTake));
            laterFace = ShopUi.Picture(content, "Later", square, view.wall);
            LaterButton = ShopUi.Press(laterFace, Leave);
            laterLabel = Words(laterFace.transform, "LaterLabel", view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.HelpLater));
        }

        protected override void PlaceOwn()
        {
            HelpLayout own = Own;
            float unit = layout.Unit;
            PlaceAt(window, own.Window, TalkLayout.WindowUnit * unit);
            ShopUi.Place(tableTop.rectTransform, own.TableTop);
            ShopUi.Place(table.rectTransform, own.Table);
            PlaceProp(own.PropFoot);

            ShopUi.Place(findFrame.rectTransform, own.Find);
            Box icon = own.FindIcon;
            Box frame = own.Find;
            ShopUi.Fit(findIcon, HelpLayout.IconPixels / HelpLayout.IconArtUnits * unit, icon.X + icon.W / 2f - frame.W / 2f, frame.H / 2f - (icon.Y + icon.H / 2f));
            ShopUi.Place(findText, own.FindText, HelpLayout.RowFont * unit);
            ShopUi.Place(payFrame.rectTransform, own.Pay);
            ShopUi.Place(paysText, own.PayText, HelpLayout.RowFont * unit);
            PlaceMoney(payBill, payAmount, own.PayAmount, HelpLayout.PayBillHeight, HelpLayout.PayFont);

            ShopUi.Place(takeFace.rectTransform, own.Take);
            ShopUi.Place(takeLabel, new Box(0f, 0f, own.Take.W, own.Take.H), TalkLayout.ButtonFont * unit);
            ShopUi.Place(laterFace.rectTransform, own.Later);
            ShopUi.Place(laterLabel, new Box(0f, 0f, own.Later.W, own.Later.H), TalkLayout.ButtonFont * unit);
        }

        // His thing stands on the table with its lowest point on the table top, whatever its own pivot.
        void PlaceProp(Box foot)
        {
            Sprite sprite = prop.sprite;
            float lift = sprite == null ? 0f : sprite.pivot.y / sprite.pixelsPerUnit * HelpLayout.PropUnit * layout.Unit;
            PlaceAt(prop, new Box(foot.X, foot.Y - lift, 0f, 0f), HelpLayout.PropUnit * layout.Unit);
        }
    }
}
