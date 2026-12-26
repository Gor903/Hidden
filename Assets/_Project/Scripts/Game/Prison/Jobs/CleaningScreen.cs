using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // Cleaning: the finger carries a mop over the floor until no spot is left.
    public sealed class CleaningScreen : JobScreen<FloorMop, CleaningLayout>
    {
        readonly Image[] windows = new Image[CleaningLayout.Windows];
        readonly Image[] spots = new Image[FloorMop.MostSpots];
        Image bucket, floor, mop;
        Vector2 last;

        public override string Job => JobCatalogue.Cleaning;
        protected override string CountKey => Strings.Key.CleaningMopped;
        protected override string HintKey => Strings.Key.CleaningHint;
        protected override string DoneKey => Strings.Key.CleaningDone;

        public bool SpotShown(int spot) => spots[spot].enabled;

        protected override CleaningLayout MakeLayout(float width, float height) => new CleaningLayout(width, height);

        protected override void BuildGame()
        {
            for (int i = 0; i < windows.Length; i++) windows[i] = ShopUi.Picture(content, "Window" + i, jobArt.clean_window, Color.white);
            bucket = ShopUi.Picture(content, "Bucket", jobArt.clean_bucket, Color.white);
            floor = ShopUi.Picture(content, "Floor", square, view.wallFront);
            for (int i = 0; i < spots.Length; i++) spots[i] = ShopUi.Picture(content, "Spot" + i, null, Color.white);
            mop = ShopUi.Picture(content, "Mop", jobArt.clean_mop, Color.white);
        }

        protected override void PlaceGame()
        {
            for (int i = 0; i < windows.Length; i++) AtPoint(windows[i], CleaningLayout.WindowUnit * Unit, Middle(Layout.Window(i)));
            AtPoint(bucket, CleaningLayout.BucketUnit * Unit, Middle(Layout.Bucket));
            ShopUi.Place(floor.rectTransform, Layout.Floor);
            RestMop();
        }

        protected override void ShowGame()
        {
            for (int i = 0; i < spots.Length; i++)
            {
                bool used = i < Task.Total;
                spots[i].gameObject.SetActive(used);
                if (used) spots[i].sprite = jobArt.FloorSpot(Task.KindOf(i));
            }
            ShowSpots();
        }

        void ShowSpots()
        {
            for (int i = 0; i < Task.Total; i++) ShowSpot(spots[i], Task.Spots, i, CleaningLayout.SpotArtRadius, Corner);
        }

        Vector2 Corner => new Vector2(Layout.Floor.X, Layout.Floor.Y);

        protected override bool Take(Vector2 at)
        {
            if (!Holds(Layout.Floor, at)) return false;
            last = at;
            Carry(at);
            return true;
        }

        protected override void Carry(Vector2 at)
        {
            AtPoint(mop, CleaningLayout.MopUnit * Unit, at);
            Task.Rub(ToTask(last - Corner), ToTask(at - Corner));
            last = at;
            ShowSpots();
        }

        protected override void Drop(Vector2 at) => RestMop();

        protected override void LetGo() => RestMop();

        void RestMop() => AtPoint(mop, CleaningLayout.MopUnit * Unit, Middle(Layout.Mop));
    }
}
