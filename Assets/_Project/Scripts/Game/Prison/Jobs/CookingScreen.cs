using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The kitchen: food is dragged from its box to the pot, in the order of the recipe on the wall.
    public sealed class CookingScreen : JobScreen<SoupCooking, CookingLayout>
    {
        const int NoFood = -1;

        readonly Image[] boxes = new Image[CookingLayout.Boxes];
        readonly Image[] foods = new Image[CookingLayout.Boxes];
        readonly Text[] names = new Text[CookingLayout.Boxes];
        readonly Image[] steps = new Image[CookingLayout.MostSteps];
        readonly Image[] stepFoods = new Image[CookingLayout.MostSteps];
        readonly Image[] ticks = new Image[CookingLayout.MostSteps];
        readonly Text[] stepNumbers = new Text[CookingLayout.MostSteps];
        Image card, pot;
        Text recipe;
        DropFrame frame;
        JobPiece carried;
        int held = NoFood;

        public override string Job => JobCatalogue.Cooking;
        protected override string CountKey => Strings.Key.CookingAdded;
        protected override string HintKey => Strings.Key.CookingHint;
        protected override string DoneKey => Strings.Key.CookingDone;

        public bool PotFramed => frame.Target != DropFrame.None;
        public string RecipeText => recipe.text;
        public bool CarriedShown => carried.Image.enabled;

        public Sprite StepFood(int step) => stepFoods[step].sprite;

        public bool Ticked(int step) => ticks[step].enabled;

        protected override CookingLayout MakeLayout(float width, float height) => new CookingLayout(width, height, Task.Steps);

        protected override void BuildGame()
        {
            card = ShopUi.Picture(content, "Card", square, view.text);
            recipe = ShopUi.Words(content, "Recipe", font, view.background, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(recipe);
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = ShopUi.Picture(content, "Step" + i, square, view.wall);
                stepFoods[i] = ShopUi.Picture(content, "StepFood" + i, jobArt.food_carrot, Color.white);
                stepNumbers[i] = ShopUi.Words(content, "StepNumber" + i, font, view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.JobNumber, i + 1));
                ShopUi.ShrinkToFit(stepNumbers[i]);
                ticks[i] = ShopUi.Picture(content, "Tick" + i, jobArt.sign_tick, Color.white);
            }
            pot = ShopUi.Picture(content, "Pot", jobArt.cook_pot, Color.white);
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i] = ShopUi.Picture(content, "Box" + i, square, view.wallFront);
                foods[i] = ShopUi.Picture(content, "Food" + i, jobArt.Food((Ingredient)i), Color.white);
                names[i] = ShopUi.Words(content, "Name" + i, font, view.text, TextAnchor.MiddleCenter, Strings.Get(NameKey((Ingredient)i)));
                ShopUi.ShrinkToFit(names[i]);
            }
            frame = new DropFrame(content, view.button);
            carried = new JobPiece(ShopUi.Picture(content, "Carried", null, Color.white));
        }

        static string NameKey(Ingredient food)
        {
            switch (food)
            {
                case Ingredient.Carrot: return Strings.Key.FoodCarrot;
                case Ingredient.Onion: return Strings.Key.FoodOnion;
                case Ingredient.Fish: return Strings.Key.FoodFish;
                case Ingredient.Mushroom: return Strings.Key.FoodMushroom;
                case Ingredient.Cheese: return Strings.Key.FoodCheese;
                case Ingredient.Salt: return Strings.Key.FoodSalt;
                default: throw new ArgumentOutOfRangeException(nameof(food));
            }
        }

        protected override void PlaceGame()
        {
            ShopUi.Place(card.rectTransform, Layout.Card);
            ShopUi.Place(recipe, Layout.CardTitle, CookingLayout.RecipeFont * Unit);
            for (int i = 0; i < steps.Length; i++)
            {
                bool used = i < Task.Steps;
                steps[i].gameObject.SetActive(used);
                stepFoods[i].gameObject.SetActive(used);
                stepNumbers[i].gameObject.SetActive(used);
                ticks[i].gameObject.SetActive(used);
                if (!used) continue;
                ShopUi.Place(steps[i].rectTransform, Layout.Step(i));
                ShopUi.Place(stepNumbers[i], Layout.StepNumber(i), CookingLayout.StepFont * Unit);
                AtPoint(ticks[i], CookingLayout.StepUnit * Unit, Middle(Layout.StepIcon(i)));
            }
            AtPoint(pot, CookingLayout.PotUnit * Unit, Middle(Layout.Pot));
            for (int i = 0; i < boxes.Length; i++)
            {
                ShopUi.Place(boxes[i].rectTransform, Layout.Ingredient(i));
                ShopUi.Place(names[i], Layout.IngredientLabel(i), JobLayout.LabelFont * Unit);
                AtPoint(foods[i], CookingLayout.BoxUnit * Unit, Middle(Layout.IngredientIcon(i)));
            }
            frame.Style(Unit);
        }

        protected override void ShowGame()
        {
            held = NoFood;
            carried.Gliding = false;
            carried.Image.enabled = false;
            ShowRecipe();
        }

        void ShowRecipe()
        {
            recipe.text = Strings.Get(Strings.Key.CookingRecipe, Task.Recipe + 1, Task.Recipes);
            for (int i = 0; i < Task.Steps; i++)
            {
                stepFoods[i].sprite = jobArt.Food(Task.At(i));
                AtPoint(stepFoods[i], CookingLayout.StepUnit * Unit, Middle(Layout.StepIcon(i)));
                ticks[i].enabled = i < Task.Added;
            }
        }

        void Apply()
        {
            AtPoint(carried.Image, (IsHolding ? CookingLayout.HeldUnit : CookingLayout.BoxUnit) * Unit, carried.Position);
            carried.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, IsHolding ? CookingLayout.HeldTurnDegrees : 0f);
        }

        // What was let go over nothing is gone once it is back in its box.
        protected override void Animate(float dt)
        {
            if (!carried.Glide(Travel(dt))) return;
            Apply();
            carried.Image.enabled = carried.Gliding;
        }

        protected override bool Take(Vector2 at)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                if (!Holds(Layout.Ingredient(i), at)) continue;
                held = i;
                carried.Image.sprite = jobArt.Food((Ingredient)i);
                carried.Image.enabled = true;
                carried.Gliding = false;
                Carry(at);
                return true;
            }
            return false;
        }

        protected override void Carry(Vector2 at)
        {
            carried.Position = at;
            Apply();
            if (Layout.OverPot(at.y)) frame.Show(0, Layout.PotFrame);
            else frame.Hide();
        }

        protected override void Drop(Vector2 at)
        {
            var food = (Ingredient)held;
            LetGo();
            if (!Layout.OverPot(at.y) || !Task.Add(food)) return;
            carried.Gliding = false;
            carried.Image.enabled = false;
            ShowRecipe();
        }

        protected override void LetGo()
        {
            frame.Hide();
            carried.Target = Middle(Layout.IngredientIcon(held));
            carried.Gliding = true;
            held = NoFood;
            Apply();
        }
    }
}
