using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The prison home's own sprites on an atlas of their own, drawn sharper than a level's.
    [CreateAssetMenu(menuName = "Hidden/Prison Art Set")]
    public sealed class PrisonArtSet : ScriptableObject
    {
        // In the roster's order after the player.
        public InmateArt[] inmates = new InmateArt[0];
        public CharacterArt officer = new CharacterArt();
        public Sprite cell_bed;
        public Sprite cell_ownBed;
        public Sprite cell_locker;
        public Sprite cell_bars;
        public Sprite job_laundry;
        public Sprite job_dishes;
        public Sprite job_workshop;
        public Sprite job_cooking;
        public Sprite job_mail_room;
        public Sprite job_library;
        public Sprite job_garden;
        public Sprite job_cleaning;
        public Sprite clothes_prisoners;
        public Sprite clothes_sheets;
        public Sprite clothes_guards;
        public Sprite laundry_basket;
        public Sprite sign_letter;
        public Sprite sign_alert;
        public Sprite sign_gift;
        public Sprite sign_bubble;
        public Sprite sign_bill;
        public Sprite sign_pointer;
        public Sprite thing_radio;
        public Sprite thing_letter;
        public Sprite thing_book;

        public Sprite Job(string id)
        {
            switch (id)
            {
                case "laundry": return job_laundry;
                case "dishes": return job_dishes;
                case "workshop": return job_workshop;
                case "cooking": return job_cooking;
                case "mail_room": return job_mail_room;
                case "library": return job_library;
                case "garden": return job_garden;
                case "cleaning": return job_cleaning;
                default: throw new ArgumentOutOfRangeException(nameof(id), id, "No drawing for this job.");
            }
        }

        public Sprite Thing(string id)
        {
            switch (id)
            {
                case "radio": return thing_radio;
                case "letter": return thing_letter;
                case "book": return thing_book;
                default: throw new ArgumentOutOfRangeException(nameof(id), id, "No drawing for this thing.");
            }
        }

        public Sprite Clothes(ClothesKind kind)
        {
            switch (kind)
            {
                case ClothesKind.Prisoners: return clothes_prisoners;
                case ClothesKind.Sheets: return clothes_sheets;
                case ClothesKind.Guards: return clothes_guards;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    // What makes one neighbour himself: his head and skin, and the thing in his cell.
    [Serializable]
    public class InmateArt
    {
        public Sprite head;
        public Sprite neck;
        public Sprite nearHand;
        public Sprite farHand;
        public Sprite prop;

        // The plain prisoner with this man's neck and hands and head.
        public DressedArt Dress(DressedArt plain)
        {
            var layers = (WearSprites[])plain.layers.Clone();
            layers[(int)WearLayer.Neck] = new WearSprites(neck, neck, neck);
            layers[(int)WearLayer.NearHand] = new WearSprites(nearHand, nearHand, nearHand);
            layers[(int)WearLayer.FarHand] = new WearSprites(farHand, farHand, farHand);
            return new DressedArt(plain.body.WithHead(head), layers);
        }
    }
}
