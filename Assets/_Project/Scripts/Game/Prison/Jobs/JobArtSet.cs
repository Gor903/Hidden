using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // What the jobs are played with, on an atlas of their own because the prison's is full; the laundry's things are still there.
    [CreateAssetMenu(menuName = "Hidden/Job Art Set")]
    public sealed class JobArtSet : ScriptableObject
    {
        public Sprite sign_tick;
        public Sprite mail_letter;
        public Sprite food_carrot;
        public Sprite food_onion;
        public Sprite food_fish;
        public Sprite food_mushroom;
        public Sprite food_cheese;
        public Sprite food_salt;
        public Sprite cook_pot;
        public Sprite dish_plate;
        public Sprite dish_sponge;
        public Sprite dish_sauce;
        public Sprite dish_crumbs;
        public Sprite dish_grease;
        public Sprite clean_window;
        public Sprite clean_bucket;
        public Sprite clean_mop;
        public Sprite clean_mud;
        public Sprite clean_puddle;
        public Sprite clean_prints;

        const int PlateSpotLooks = 3;

        // The spots of a plate take turns between the looks.
        public Sprite PlateSpot(int spot)
        {
            switch (spot % PlateSpotLooks)
            {
                case 0: return dish_sauce;
                case 1: return dish_crumbs;
                default: return dish_grease;
            }
        }

        public Sprite FloorSpot(int kind)
        {
            switch (kind)
            {
                case 0: return clean_mud;
                case 1: return clean_puddle;
                case 2: return clean_prints;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public Sprite Food(Ingredient ingredient)
        {
            switch (ingredient)
            {
                case Ingredient.Carrot: return food_carrot;
                case Ingredient.Onion: return food_onion;
                case Ingredient.Fish: return food_fish;
                case Ingredient.Mushroom: return food_mushroom;
                case Ingredient.Cheese: return food_cheese;
                case Ingredient.Salt: return food_salt;
                default: throw new ArgumentOutOfRangeException(nameof(ingredient));
            }
        }
    }
}
