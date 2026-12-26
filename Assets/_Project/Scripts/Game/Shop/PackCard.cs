using System;
using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // One money pack to tap: its stack of bills, the amount and the price, a green frame while chosen.
    sealed class PackCard
    {
        readonly ViewConfig view;
        readonly Image frame;
        readonly Image face;
        readonly RectTransform stack;
        readonly Image amountBill;
        readonly Text amount;
        readonly Text price;
        readonly IReadOnlyList<BillStack.Piece> pieces;
        readonly Image[] drawn;

        public PackDef Pack { get; }
        public Button Button { get; }
        public string PriceText => price.text;
        public string AmountText => amount.text;

        public PackCard(Transform parent, PackDef pack, int index, ShopArtSet art, Sprite square, Font font, ViewConfig view, Action<string> tapped)
        {
            Pack = pack;
            this.view = view;
            frame = ShopUi.Picture(parent, pack.id, square, view.wallFront);
            Button = ShopUi.Press(frame, () => tapped(pack.id));
            face = ShopUi.Picture(frame.transform, "Face", square, view.wallFront);
            stack = ShopUi.Node(frame.transform, "Stack");

            pieces = BillStack.Of(index);
            drawn = new Image[pieces.Count];
            for (int i = 0; i < drawn.Length; i++) drawn[i] = DrawPiece(pieces[i], art, square);

            amountBill = ShopUi.Picture(frame.transform, "AmountBill", art.ui_bill, Color.white);
            amount = ShopUi.Label(frame.transform, "Amount", font, view.kit.money, TextAnchor.MiddleLeft);
            amount.text = MoneyText.Of(pack.money);
            price = ShopUi.Label(frame.transform, "Price", font, view.shop.price, TextAnchor.MiddleCenter);
        }

        Image DrawPiece(BillStack.Piece piece, ShopArtSet art, Sprite square)
        {
            ShopConfig shop = view.shop;
            switch (piece.Kind)
            {
                case BillStack.PieceKind.Bill:
                    return ShopUi.Picture(stack, "Bill", art.ui_bill, Color.white);
                case BillStack.PieceKind.Band:
                    return ShopUi.Picture(stack, "Band", square, shop.billBand);
                default:
                    return ShopUi.Picture(stack, "Slab", square, piece.Kind == BillStack.PieceKind.Dark ? shop.billDark : shop.billLight);
            }
        }

        public void Refresh(ShopModel shop)
        {
            frame.color = shop.Pack == Pack ? view.button : view.wallFront;
            price.text = shop.Price(Pack.id);
        }

        public void Relayout(ShopLayout layout, int index)
        {
            float unit = layout.Unit;
            Box card = layout.PackCard(index);
            float border = ShopLayout.CardBorder * unit;
            ShopUi.Place(frame.rectTransform, card);
            ShopUi.Place(face.rectTransform, new Box(border, border, card.W - 2f * border, card.H - 2f * border));
            PlaceStack(layout.PackPicture);

            Box amountBox = layout.PackAmount;
            ShopUi.Place(amount, amountBox, ShopLayout.PackAmountFont * unit);
            float bill = ShopLayout.AmountBillWidth * unit;
            float gap = ShopLayout.BillGap * unit;
            float width = amount.preferredWidth;
            float left = amountBox.X + (amountBox.W - bill - gap - width) / 2f;
            ShopUi.Place(amount, new Box(left + bill + gap, amountBox.Y, width, amountBox.H), ShopLayout.PackAmountFont * unit);
            ShopUi.PlaceBill(amountBill, ShopLayout.AmountBillWidth, unit, left + bill / 2f, amountBox.Y + amountBox.H / 2f);
            ShopUi.Place(price, layout.PackPrice, ShopLayout.PackPriceFont * unit);
        }

        // The stack's own 120x54 box is scaled to the picture and centred in it.
        void PlaceStack(Box picture)
        {
            float scale = Mathf.Min(picture.W / BillStack.Width, picture.H / BillStack.Height);
            ShopUi.Place(stack, new Box(picture.X + (picture.W - BillStack.Width * scale) / 2f, picture.Y + (picture.H - BillStack.Height * scale) / 2f,
                BillStack.Width * scale, BillStack.Height * scale));
            // The stack's middle in its own coordinates, which a bill is measured from.
            float middleX = BillStack.Left + BillStack.Width / 2f;
            float middleY = BillStack.Top + BillStack.Height / 2f;
            for (int i = 0; i < drawn.Length; i++)
            {
                Box box = pieces[i].Box;
                if (pieces[i].Kind != BillStack.PieceKind.Bill)
                {
                    ShopUi.Place(drawn[i].rectTransform, new Box((box.X - BillStack.Left) * scale, (box.Y - BillStack.Top) * scale, box.W * scale, box.H * scale));
                    continue;
                }
                ShopUi.Fit(drawn[i], scale, (box.X + box.W / 2f - middleX) * scale, -(box.Y + box.H / 2f - middleY) * scale);
                // Unity turns the other way round than the concept.
                drawn[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -pieces[i].Degrees);
            }
        }
    }
}
