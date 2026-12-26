using System;

namespace Hidden.Core
{
    // The kitchen: a few soups one after another, each with its own recipe to follow in order.
    public sealed class SoupCooking : JobTask
    {
        public const int Kinds = 6;

        readonly Ingredient[] recipes;

        public int Recipes { get; }
        public int Steps { get; }
        public override int Total => recipes.Length;
        // The soup in the pot, from 0; the last one stays once everything is added.
        public int Recipe => Math.Min(Count / Steps, Recipes - 1);
        // How many of its ingredients are in.
        public int Added => Count - Recipe * Steps;

        public SoupCooking(CookingConfig config, ulong seed)
        {
            if (config.recipes < 1 || config.steps < 1 || config.steps > Kinds) throw new ArgumentException("A soup needs 1 to " + Kinds + " ingredients.");
            Recipes = config.recipes;
            Steps = config.steps;
            var rng = new Rng(seed);
            var shelf = new Ingredient[Kinds];
            for (int i = 0; i < shelf.Length; i++) shelf[i] = (Ingredient)i;
            recipes = new Ingredient[Recipes * Steps];
            for (int recipe = 0; recipe < Recipes; recipe++)
            {
                rng.Shuffle(shelf);
                Array.Copy(shelf, 0, recipes, recipe * Steps, Steps);
            }
        }

        // An ingredient of the soup in the pot.
        public Ingredient At(int step) => recipes[Recipe * Steps + step];

        // False for anything but the next one: it goes back to the shelf.
        public bool Add(Ingredient ingredient)
        {
            if (Done || recipes[Count] != ingredient) return false;
            Count++;
            return true;
        }
    }
}
