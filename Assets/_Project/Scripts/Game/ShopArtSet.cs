using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The sharper pictures of the shop, on their own atlas; one art unit is one world unit here too, so the same code draws either set.
    [CreateAssetMenu(menuName = "Hidden/Shop Art Set")]
    public sealed class ShopArtSet : ScriptableObject
    {
        public PrisonerArt prisoner = new PrisonerArt();
        public Sprite icon_none;
        public Sprite icon_bracelet;
        public Sprite icon_beads;
        public Sprite icon_earring;
        public Sprite ui_back;
        public Sprite ui_turn;
        public Sprite ui_disc;
        public Sprite stage_window;
        public Sprite kit_bottle;
        public Sprite kit_smoke;
        public Sprite kit_jammer;
        public Sprite kit_shock;
        public Sprite kit_knife;
        public Sprite kit_gun;
        public Sprite kit_shard;
        public Sprite guard_headOut;
        public Sprite guard_capOff;
        public Sprite ui_bill;
        public Sprite ui_ring;
        public Sprite ui_envelope;
        public Sprite ui_eye;
        public Sprite ui_clock;

        public Sprite Of(KitItem item)
        {
            switch (item)
            {
                case KitItem.Bottle: return kit_bottle;
                case KitItem.Smoke: return kit_smoke;
                case KitItem.Jammer: return kit_jammer;
                case KitItem.Shock: return kit_shock;
                case KitItem.Knife: return kit_knife;
                case KitItem.Gun: return kit_gun;
                default: throw new ArgumentOutOfRangeException(nameof(item));
            }
        }
    }
}
