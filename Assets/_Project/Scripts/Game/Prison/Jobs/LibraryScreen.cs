using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The library: a book is dragged to where its number belongs and changes places with the one there.
    public sealed class LibraryScreen : JobScreen<BookShelves, LibraryLayout>
    {
        const int Nobody = -1;
        // The number's place on a book, as shares of its picture from the lower left corner.
        static readonly Rect NumberPlace = new Rect(0.06f, 0.08f, 0.88f, 0.2f);

        readonly Image[] cases = new Image[LibraryLayout.Shelves];
        readonly Image[] insides = new Image[LibraryLayout.Shelves];
        // By place, not by book: a move changes what two places show.
        readonly JobPiece[] books = new JobPiece[LibraryLayout.Shelves * LibraryLayout.MostBooks];
        readonly Text[] numbers = new Text[LibraryLayout.Shelves * LibraryLayout.MostBooks];
        readonly Image[] ticks = new Image[LibraryLayout.Shelves * LibraryLayout.MostBooks];
        DropFrame frame;
        int top;
        int held = Nobody;
        // From the finger to the held book's foot.
        Vector2 grip;

        public override string Job => JobCatalogue.Library;
        protected override string CountKey => Strings.Key.LibrarySorted;
        protected override string HintKey => Strings.Key.LibraryHint;
        protected override string DoneKey => Strings.Key.LibraryDone;

        public int FramedPlace => frame.Target;

        public string NumberText(int place) => numbers[place].text;

        public bool Ticked(int place) => ticks[place].enabled;

        public Vector2 BookPosition(int place) => books[place].Position;

        protected override LibraryLayout MakeLayout(float width, float height) => new LibraryLayout(width, height, Task.PerShelf);

        protected override void BuildGame()
        {
            for (int i = 0; i < cases.Length; i++)
            {
                cases[i] = ShopUi.Picture(content, "Case" + i, square, view.prison.bookcase);
                insides[i] = ShopUi.Picture(content, "Inside" + i, square, view.background);
            }
            // Behind the books, whose places are a little apart.
            frame = new DropFrame(content, view.button);
            for (int i = 0; i < books.Length; i++)
            {
                books[i] = new JobPiece(ShopUi.Picture(content, "Book" + i, jobArt.book_bands, Color.white));
                numbers[i] = Written(books[i].Image, NumberPlace);
                ticks[i] = ShopUi.Picture(books[i].Image.transform, "Tick", jobArt.sign_tick, Color.white);
            }
            top = books[books.Length - 1].Image.transform.GetSiblingIndex();
        }

        protected override void PlaceGame()
        {
            for (int i = 0; i < cases.Length; i++)
            {
                ShopUi.Place(cases[i].rectTransform, Layout.Case(i));
                ShopUi.Place(insides[i].rectTransform, Layout.Inside(i));
            }
            foreach (Text number in numbers) Sized(number, LibraryLayout.NumberFont);
            foreach (Image tick in ticks) ShopUi.Fit(tick, LibraryLayout.TickUnit * Unit, 0f, 0f);
            frame.Style(Unit);
        }

        protected override void ShowGame()
        {
            held = Nobody;
            for (int i = 0; i < cases.Length; i++)
            {
                cases[i].gameObject.SetActive(i < Task.Shelves);
                insides[i].gameObject.SetActive(i < Task.Shelves);
            }
            for (int place = 0; place < books.Length; place++)
            {
                bool used = place < Task.Total;
                books[place].Image.gameObject.SetActive(used);
                if (!used) continue;
                ShowBook(place);
                books[place].Put(Middle(Layout.Foot(place)));
                Apply(place);
            }
        }

        void ShowBook(int place)
        {
            books[place].Image.sprite = jobArt.Book(Task.Number(place));
            numbers[place].text = Strings.Get(Strings.Key.JobNumber, Task.Number(place));
            ticks[place].enabled = Task.InPlace(place);
        }

        void Apply(int place) => AtPoint(books[place].Image, LibraryLayout.BookUnit * Unit, books[place].Position);

        protected override void Animate(float dt)
        {
            for (int place = 0; place < Task.Total; place++)
                if (books[place].Glide(Travel(dt))) Apply(place);
        }

        // A shelf the job does not use holds no books.
        int PlaceUnder(Vector2 at)
        {
            int place = Layout.PlaceAt(at.x, at.y);
            return place < Task.Total ? place : Nobody;
        }

        // A book that stands right stays where it is.
        protected override bool Take(Vector2 at)
        {
            int place = PlaceUnder(at);
            if (place == Nobody || Task.InPlace(place)) return false;
            held = place;
            books[place].Gliding = false;
            books[place].Image.transform.SetSiblingIndex(top);
            grip = Middle(Layout.Foot(place)) - at;
            Carry(at);
            return true;
        }

        protected override void Carry(Vector2 at)
        {
            books[held].Position = at + grip;
            Apply(held);
            int place = PlaceUnder(at);
            // Its own place is no move, a book that stands right makes no room, and no book changes shelves.
            if (place == Nobody || place == held || Task.InPlace(place) || place / Task.PerShelf != held / Task.PerShelf) frame.Hide();
            else frame.Show(place, Layout.Frame(place));
        }

        protected override void Drop(Vector2 at)
        {
            int from = held;
            Vector2 left = books[from].Position;
            LetGo();
            int to = PlaceUnder(at);
            if (to == Nobody || !Task.Put(from, to)) return;
            Settle(to, left);
            Settle(from, Middle(Layout.Foot(to)));
        }

        // The book now at that place comes to it from there.
        void Settle(int place, Vector2 from)
        {
            ShowBook(place);
            books[place].Position = from;
            books[place].Target = Middle(Layout.Foot(place));
            books[place].Gliding = true;
            Apply(place);
        }

        protected override void LetGo()
        {
            frame.Hide();
            books[held].Target = Middle(Layout.Foot(held));
            books[held].Gliding = true;
            held = Nobody;
        }
    }
}
