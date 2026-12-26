using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The garden: the finger carries a can, and a plant drinks while the can is held on it.
    public sealed class GardenScreen : JobScreen<PlantCare, GardenLayout>
    {
        const int Nobody = -1;

        readonly Image[] cards = new Image[GardenLayout.MostPlants];
        readonly Image[] plants = new Image[GardenLayout.MostPlants];
        readonly Image[] moistTracks = new Image[GardenLayout.MostPlants];
        readonly Image[] moistFills = new Image[GardenLayout.MostPlants];
        readonly Image[] waterTracks = new Image[GardenLayout.MostPlants];
        readonly Image[] waterFills = new Image[GardenLayout.MostPlants];
        Image window, can, drops;
        Vector2 finger;
        int poured = Nobody;

        public override string Job => JobCatalogue.Garden;
        protected override string CountKey => Strings.Key.GardenWatered;
        protected override string HintKey => Strings.Key.GardenHint;
        protected override string DoneKey => Strings.Key.GardenDone;

        public bool DropsShown => drops.enabled;

        public string PlantArt(int plant) => plants[plant].sprite.name;

        public float MoistWidth(int plant) => moistFills[plant].rectTransform.sizeDelta.x;

        public float WaterWidth(int plant) => waterFills[plant].rectTransform.sizeDelta.x;

        protected override GardenLayout MakeLayout(float width, float height) => new GardenLayout(width, height);

        protected override void BuildGame()
        {
            window = ShopUi.Picture(content, "Window", jobArt.clean_window, Color.white);
            for (int i = 0; i < plants.Length; i++)
            {
                cards[i] = ShopUi.Picture(content, "Card" + i, square, view.wall);
                plants[i] = ShopUi.Picture(content, "Plant" + i, jobArt.garden_fresh, Color.white);
                moistTracks[i] = ShopUi.Picture(content, "MoistTrack" + i, square, view.background);
                moistFills[i] = ShopUi.Picture(content, "Moist" + i, square, view.prison.barFill);
                waterTracks[i] = ShopUi.Picture(content, "WaterTrack" + i, square, view.background);
                waterFills[i] = ShopUi.Picture(content, "Water" + i, square, view.prison.dishWater);
            }
            drops = ShopUi.Picture(content, "Drops", jobArt.garden_drops, Color.white);
            can = ShopUi.Picture(content, "Can", jobArt.garden_can, Color.white);
        }

        protected override void PlaceGame()
        {
            AtPoint(window, CleaningLayout.WindowUnit * Unit, Middle(Layout.Window));
            for (int i = 0; i < plants.Length; i++)
            {
                ShopUi.Place(cards[i].rectTransform, Layout.Card(i));
                ShopUi.Place(moistTracks[i].rectTransform, Layout.Moist(i));
                ShopUi.Place(waterTracks[i].rectTransform, Layout.Water(i));
            }
            RestCan();
        }

        protected override void ShowGame()
        {
            for (int i = 0; i < plants.Length; i++)
            {
                bool used = i < Task.Total;
                cards[i].gameObject.SetActive(used);
                plants[i].gameObject.SetActive(used);
                moistTracks[i].gameObject.SetActive(used);
                moistFills[i].gameObject.SetActive(used);
                waterTracks[i].gameObject.SetActive(used);
                waterFills[i].gameObject.SetActive(used);
            }
            ShowPlants();
        }

        void ShowPlants()
        {
            for (int i = 0; i < Task.Total; i++)
            {
                bool watered = Task.Watered(i);
                Sprite look = watered ? jobArt.garden_bloom : Task.Dry(i) ? jobArt.garden_dry : Task.Moist(i) <= GardenLayout.ThirstyShare ? jobArt.garden_thirsty : jobArt.garden_fresh;
                plants[i].sprite = look;
                AtPoint(plants[i], GardenLayout.PlantUnit * Unit, Middle(Layout.Foot(i)));
                // A watered plant has no more time to lose.
                moistTracks[i].enabled = moistFills[i].enabled = !watered;
                Fill(moistFills[i], Layout.Moist(i), Task.Moist(i));
                Fill(waterFills[i], Layout.Water(i), Task.Water(i));
            }
        }

        // In whole pixels, so a bar is drawn again only when it looks different.
        static void Fill(Image fill, Box box, float share) => ShopUi.Place(fill.rectTransform, new Box(box.X, box.Y, Mathf.Round(box.W * share), box.H));

        protected override void Animate(float dt)
        {
            ShowPlants();
            ShowDrops();
        }

        protected override bool Take(Vector2 at)
        {
            if (!Holds(Layout.Play, at)) return false;
            Carry(at);
            return true;
        }

        protected override void Carry(Vector2 at)
        {
            finger = at;
            AtPoint(can, GardenLayout.CanUnit * Unit, at);
            poured = Layout.PlantAt(at.x, at.y, Task.Total);
            Task.Pour(poured);
            ShowDrops();
        }

        void ShowDrops()
        {
            drops.enabled = poured != Nobody && !Task.Watered(poured);
            if (!drops.enabled) return;
            float fallen = Mathf.Repeat(Task.Seconds * GardenLayout.DropsPerSecond, 1f);
            AtPoint(drops, GardenLayout.DropsUnit * Unit, finger + new Vector2(0f, fallen * GardenLayout.DropsFall * Unit));
        }

        protected override void Drop(Vector2 at) => LetGo();

        protected override void LetGo()
        {
            Task.Pour(Nobody);
            RestCan();
        }

        void RestCan()
        {
            poured = Nobody;
            drops.enabled = false;
            AtPoint(can, GardenLayout.CanUnit * Unit, Middle(Layout.Can));
        }
    }
}
