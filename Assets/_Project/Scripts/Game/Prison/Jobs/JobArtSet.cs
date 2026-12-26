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
