using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The mail room: the top letter of the pile is dragged up to the hole with its cell's number.
    public sealed class MailScreen : JobScreen<MailSort, MailLayout>
    {
        const int NoHole = -1;
        // The address fills the lower half of a letter; the shares are from its lower left corner.
        static readonly Rect AddressPlace = new Rect(0.08f, 0.06f, 0.84f, 0.5f);

        readonly Image[] holes = new Image[MailLayout.Holes];
        readonly Image[] openings = new Image[MailLayout.Holes];
        readonly Image[] posted = new Image[MailLayout.Holes];
        readonly Text[] numbers = new Text[MailLayout.Holes];
        readonly JobPiece[] letters = new JobPiece[MailLayout.Pile];
        readonly Text[] addresses = new Text[MailLayout.Pile];
        DropFrame frame;

        public override string Job => JobCatalogue.MailRoom;
        protected override string CountKey => Strings.Key.MailSent;
        protected override string HintKey => Strings.Key.MailHint;
        protected override string DoneKey => Strings.Key.MailDone;

        public int FramedHole => frame.Target;
        public string Address => addresses[0].text;

        public bool PostedShown(int hole) => posted[hole].enabled;

        public Vector2 LetterPosition(int place) => letters[place].Position;

        protected override MailLayout MakeLayout(float width, float height) => new MailLayout(width, height);

        protected override void BuildGame()
        {
            for (int i = 0; i < holes.Length; i++)
            {
                holes[i] = ShopUi.Picture(content, "Hole" + i, square, view.wall);
                openings[i] = ShopUi.Picture(content, "Opening" + i, square, view.background);
                posted[i] = ShopUi.Picture(content, "Posted" + i, jobArt.mail_letter, Color.white);
                numbers[i] = ShopUi.Words(content, "Number" + i, font, view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.JobNumber, i + 1));
                ShopUi.ShrinkToFit(numbers[i]);
            }
            frame = new DropFrame(content, view.button);
            // The last one first, so the top letter lies over the others.
            for (int place = letters.Length - 1; place >= 0; place--)
            {
                letters[place] = new JobPiece(ShopUi.Picture(content, "Letter" + place, jobArt.mail_letter, Color.white));
                addresses[place] = Written(letters[place].Image, AddressPlace);
            }
        }

        protected override void PlaceGame()
        {
            for (int i = 0; i < holes.Length; i++)
            {
                ShopUi.Place(holes[i].rectTransform, Layout.Hole(i));
                ShopUi.Place(openings[i].rectTransform, Layout.Opening(i));
                ShopUi.Place(numbers[i], Layout.Number(i), MailLayout.NumberFont * Unit);
                AtPoint(posted[i], MailLayout.PostedUnit * Unit, Middle(Layout.Opening(i)));
            }
            foreach (Text address in addresses) Sized(address, MailLayout.LetterFont);
            frame.Style(Unit);
        }

        protected override void ShowGame()
        {
            Refill();
            for (int place = 0; place < letters.Length; place++)
            {
                letters[place].Put(letters[place].Target);
                Apply(place);
            }
        }

        // The pile as the task has it now, every letter coming up from one place below.
        void Refill()
        {
            for (int place = 0; place < letters.Length; place++)
            {
                JobPiece letter = letters[place];
                int hole = Task.At(place);
                letter.Image.gameObject.SetActive(hole >= 0);
                if (hole >= 0) addresses[place].text = Strings.Get(Strings.Key.MailLetter, hole + 1);
                letter.Position = Middle(Layout.Letter(place + 1));
                letter.Target = Middle(Layout.Letter(place));
                letter.Gliding = true;
            }
            for (int i = 0; i < posted.Length; i++) posted[i].enabled = Task.Posted(i) > 0;
        }

        void Apply(int place)
        {
            AtPoint(letters[place].Image, MailLayout.LetterUnit * Unit, letters[place].Position);
            letters[place].Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, place == 0 && IsHolding ? MailLayout.HeldTurnDegrees : 0f);
        }

        protected override void Animate(float dt)
        {
            for (int place = 0; place < letters.Length; place++)
                if (letters[place].Glide(Travel(dt))) Apply(place);
        }

        protected override bool Take(Vector2 at)
        {
            if (!Holds(Layout.Letter(0), at)) return false;
            letters[0].Gliding = false;
            Carry(at);
            return true;
        }

        protected override void Carry(Vector2 at)
        {
            letters[0].Position = at;
            Apply(0);
            int hole = Layout.HoleAt(at.x, at.y);
            if (hole == NoHole) frame.Hide();
            else frame.Show(hole, Layout.HoleFrame(hole));
        }

        protected override void Drop(Vector2 at)
        {
            LetGo();
            if (!Task.Drop(Layout.HoleAt(at.x, at.y))) return;
            Refill();
            for (int place = 0; place < letters.Length; place++) Apply(place);
        }

        protected override void LetGo()
        {
            frame.Hide();
            letters[0].Gliding = true;
            Apply(0);
        }
    }
}
