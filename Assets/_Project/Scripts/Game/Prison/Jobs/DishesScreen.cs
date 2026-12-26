using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The dishes: the finger carries a sponge over the plate in the sink; a clean plate goes up to the shelf by itself.
    public sealed class DishesScreen : JobScreen<DishWash, DishesLayout>
    {
        readonly JobPiece[] rack = new JobPiece[DishesLayout.MostPlates];
        readonly Image[] spots = new Image[DishesLayout.MostSpots];
        Image shelf, sink, water, plate, sponge;
        Vector2 last;

        public override string Job => JobCatalogue.Dishes;
        protected override string CountKey => Strings.Key.DishesWashed;
        protected override string HintKey => Strings.Key.DishesHint;
        protected override string DoneKey => Strings.Key.DishesDone;

        public bool SpotShown(int spot) => spots[spot].enabled;

        public bool Racked(int i) => rack[i].Image.enabled;

        protected override DishesLayout MakeLayout(float width, float height) => new DishesLayout(width, height, Task.Total);

        protected override void BuildGame()
        {
            shelf = ShopUi.Picture(content, "Shelf", square, view.wallFront);
            sink = ShopUi.Picture(content, "Sink", square, view.prison.beltTop);
            water = ShopUi.Picture(content, "Water", square, view.prison.dishWater);
            plate = ShopUi.Picture(content, "Plate", jobArt.dish_plate, Color.white);
            for (int i = 0; i < spots.Length; i++) spots[i] = ShopUi.Picture(content, "Spot" + i, jobArt.PlateSpot(i), Color.white);
            for (int i = 0; i < rack.Length; i++) rack[i] = new JobPiece(ShopUi.Picture(content, "Rack" + i, jobArt.dish_plate, Color.white));
            sponge = ShopUi.Picture(content, "Sponge", jobArt.dish_sponge, Color.white);
        }

        protected override void PlaceGame()
        {
            ShopUi.Place(shelf.rectTransform, Layout.Shelf);
            ShopUi.Place(sink.rectTransform, Layout.Sink);
            ShopUi.Place(water.rectTransform, Layout.Water);
            AtPoint(plate, DishesLayout.PlateUnit * Unit, Middle(Layout.Plate));
            RestSponge();
        }

        protected override void ShowGame()
        {
            for (int i = 0; i < rack.Length; i++)
            {
                rack[i].Image.enabled = i < Task.Count;
                rack[i].Put(Middle(Layout.Rack(i)));
                ApplyRack(i);
            }
            ShowPlate();
        }

        void ApplyRack(int i) => AtPoint(rack[i].Image, DishesLayout.RackUnit * Unit, rack[i].Position);

        void ShowPlate()
        {
            RubSpots dirt = Task.Plate;
            for (int i = 0; i < spots.Length; i++)
            {
                if (i < dirt.Total) ShowSpot(spots[i], dirt, i, DishesLayout.SpotArtRadius, Middle(Layout.Plate));
                else spots[i].enabled = false;
            }
        }

        protected override void Animate(float dt)
        {
            for (int i = 0; i < rack.Length; i++)
                if (rack[i].Glide(Travel(dt))) ApplyRack(i);
        }

        // Anywhere at the sink, so the first stroke may start beside the plate.
        protected override bool Take(Vector2 at)
        {
            if (!Holds(Layout.Sink, at)) return false;
            last = at;
            Carry(at);
            return true;
        }

        protected override void Carry(Vector2 at)
        {
            AtPoint(sponge, DishesLayout.SpongeUnit * Unit, at);
            Vector2 middle = Middle(Layout.Plate);
            bool washed = Task.Rub(ToTask(last - middle), ToTask(at - middle));
            last = at;
            if (washed) Rack(Task.Count - 1);
            ShowPlate();
        }

        void Rack(int i)
        {
            rack[i].Image.enabled = true;
            rack[i].Position = Middle(Layout.Plate);
            rack[i].Target = Middle(Layout.Rack(i));
            rack[i].Gliding = true;
            ApplyRack(i);
        }

        protected override void Drop(Vector2 at) => RestSponge();

        protected override void LetGo() => RestSponge();

        void RestSponge() => AtPoint(sponge, DishesLayout.SpongeUnit * Unit, Middle(Layout.Sponge));
    }
}
