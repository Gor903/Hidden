using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The laundry job: pieces come along a belt and are dragged into their baskets; it plays what the sort says and never decides anything.
    public sealed class LaundryScreen : JobScreen<LaundrySort, LaundryLayout>
    {
        const int NoPlace = -1;
        const int NoBasket = -1;

        readonly JobPiece[] pieces = new JobPiece[LaundryLayout.Places];
        readonly Image[] baskets = new Image[LaundryLayout.Baskets];
        readonly Image[,] shirts = new Image[LaundryLayout.Baskets, LaundryLayout.BasketPieces];
        readonly Text[] labels = new Text[LaundryLayout.Baskets];
        readonly Image[] washers = new Image[LaundryLayout.Baskets];
        readonly Image[] rollers = new Image[LaundryLayout.Rollers * 2];
        readonly int[] counts = new int[LaundryLayout.Baskets];
        LaundrySort counted;
        DropFrame frame;
        Image belt, beltTop;
        int held = NoPlace;

        public override string Job => JobCatalogue.Laundry;
        protected override string CountKey => Strings.Key.LaundrySorted;
        protected override string HintKey => Strings.Key.LaundryHint;
        protected override string DoneKey => Strings.Key.LaundryDone;

        public int FramedBasket => frame.Target;
        public Graphic FrameGraphic => frame.Graphic;
        public string SortedText => CountText;

        public int BasketCount(int basket) => counts[basket];

        public Vector2 PiecePosition(int place) => pieces[place].Position;

        protected override LaundryLayout MakeLayout(float width, float height) => new LaundryLayout(width, height);

        protected override void BuildGame()
        {
            for (int i = 0; i < washers.Length; i++) washers[i] = ShopUi.Picture(content, "Washer" + i, prisonArt.job_laundry, Color.white);
            belt = ShopUi.Picture(content, "Belt", square, view.wallFront);
            beltTop = ShopUi.Picture(content, "BeltTop", square, view.prison.beltTop);
            for (int i = 0; i < LaundryLayout.Rollers; i++)
            {
                rollers[2 * i] = ShopUi.Picture(content, "Roller" + i, art.ui_disc, view.wall);
                rollers[2 * i + 1] = ShopUi.Picture(content, "RollerHub" + i, art.ui_disc, view.background);
            }
            for (int i = 0; i < baskets.Length; i++)
            {
                for (int n = 0; n < LaundryLayout.BasketPieces; n++) shirts[i, n] = ShopUi.Picture(content, "Shirt" + i + n, prisonArt.Clothes((ClothesKind)i), Color.white);
                baskets[i] = ShopUi.Picture(content, "Basket" + i, prisonArt.laundry_basket, Color.white);
                labels[i] = ShopUi.Words(content, "Label" + i, font, view.text, TextAnchor.MiddleCenter, Strings.Get(LabelKey((ClothesKind)i)));
                ShopUi.ShrinkToFit(labels[i]);
            }
            frame = new DropFrame(content, view.button);
            RectTransform pieceRoot = ShopUi.Stretched(content, "Pieces");
            for (int place = 0; place < pieces.Length; place++) pieces[place] = new JobPiece(ShopUi.Picture(pieceRoot, "Piece" + place, null, Color.white));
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

        protected override void PlaceGame()
        {
            ShopUi.Place(belt.rectTransform, Layout.Belt);
            ShopUi.Place(beltTop.rectTransform, Layout.BeltTop);
            for (int i = 0; i < LaundryLayout.Rollers; i++)
            {
                Box roller = Layout.Roller(i);
                ShopUi.Place(rollers[2 * i].rectTransform, roller);
                float hub = roller.W / 3f;
                ShopUi.Place(rollers[2 * i + 1].rectTransform, new Box(roller.X + (roller.W - hub) / 2f, roller.Y + (roller.H - hub) / 2f, hub, hub));
            }
            for (int i = 0; i < LaundryLayout.Baskets; i++) PlaceBasket(i);
            frame.Style(Unit);
        }

        void PlaceBasket(int i)
        {
            ShopUi.Place(labels[i], Layout.BasketLabel(i), JobLayout.LabelFont * Unit);
            AtPoint(baskets[i], LaundryLayout.BasketUnit * Unit, Middle(Layout.BasketMiddle(i)));
            AtPoint(washers[i], LaundryLayout.WasherUnit * Unit, Middle(Layout.Washer(i)));
            for (int n = 0; n < LaundryLayout.BasketPieces; n++)
            {
                AtPoint(shirts[i, n], LaundryLayout.BasketPieceUnit * Unit, Middle(Layout.BasketPiece(i, n)));
                shirts[i, n].rectTransform.localRotation = Quaternion.Euler(0f, 0f, LaundryLayout.BasketPieceTurn(n));
            }
        }

        protected override void ShowGame()
        {
            // A new screen size shows the same sort again, whose baskets are not empty.
            if (counted != Task) Array.Clear(counts, 0, counts.Length);
            counted = Task;
            for (int place = 0; place < pieces.Length; place++)
            {
                Refill(place);
                pieces[place].Put(pieces[place].Target);
                ApplyPiece(place);
            }
            ShowShirts();
        }

        // A place gets whatever the sort has there now, and starts one place further back.
        void Refill(int place)
        {
            JobPiece piece = pieces[place];
            int at = Task.At(place);
            piece.Image.enabled = at >= 0;
            if (at < 0) return;
            piece.Image.sprite = prisonArt.Clothes(Task.KindOf(at));
            piece.Target = Middle(Layout.Piece(place));
            piece.Position = Middle(Layout.Piece(place + 1));
            piece.Gliding = true;
        }

        void ApplyPiece(int place)
        {
            JobPiece piece = pieces[place];
            bool lifted = place == held;
            AtPoint(piece.Image, (lifted ? LaundryLayout.HeldPieceUnit : LaundryLayout.BeltPieceUnit) * Unit, piece.Position);
            piece.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, lifted ? LaundryLayout.HeldTurnDegrees : 0f);
        }

        void ShowShirts()
        {
            for (int i = 0; i < LaundryLayout.Baskets; i++)
                for (int n = 0; n < LaundryLayout.BasketPieces; n++) shirts[i, n].enabled = counts[i] > n;
        }

        protected override void Animate(float dt)
        {
            for (int place = 0; place < pieces.Length; place++)
                if (pieces[place].Glide(Travel(dt))) ApplyPiece(place);
        }

        protected override bool Take(Vector2 at)
        {
            for (int place = 0; place < pieces.Length; place++)
            {
                if (Task.At(place) < 0 || !Holds(Layout.Piece(place), at)) continue;
                held = place;
                pieces[place].Gliding = false;
                pieces[place].Image.transform.SetAsLastSibling();
                Carry(at);
                return true;
            }
            return false;
        }

        protected override void Carry(Vector2 at)
        {
            pieces[held].Position = at;
            ApplyPiece(held);
            int basket = Layout.BasketAt(at.x, at.y);
            if (basket == NoBasket) frame.Hide();
            else frame.Show(basket, Layout.BasketFrame(basket));
        }

        protected override void Drop(Vector2 at)
        {
            int place = held;
            int basket = Layout.BasketAt(at.x, at.y);
            LetGo();
            if (basket == NoBasket || !Task.Drop(place, (ClothesKind)basket)) return;
            counts[basket]++;
            for (int behind = place; behind < pieces.Length; behind++)
            {
                Refill(behind);
                ApplyPiece(behind);
            }
            ShowShirts();
        }

        // The piece lets go where it is and glides home along the belt.
        protected override void LetGo()
        {
            int place = held;
            held = NoPlace;
            frame.Hide();
            pieces[place].Target = Middle(Layout.Piece(place));
            pieces[place].Gliding = true;
            ApplyPiece(place);
        }
    }
}
