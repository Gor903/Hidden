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
    }
}
