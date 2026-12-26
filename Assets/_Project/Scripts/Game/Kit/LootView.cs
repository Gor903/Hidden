using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The envelope lying on the floor and the bill that flies off a robbed guard; both are made up front, so a frame allocates nothing.
    public sealed class LootView
    {
        // The pictures' art is this many units wide.
        const float EnvelopeUnits = 38f;
        const float BillUnits = 38f;

        readonly Loot loot;
        readonly SpriteRenderer envelope;
        readonly SpriteRenderer thing;
        readonly SpriteRenderer bill;
        readonly float flySeconds;
        BillPath path;
        float flown;

        public bool EnvelopeShown => envelope.enabled;
        public bool BillShown => bill.enabled;
        public bool ThingShown => thing.enabled;

        public LootView(Transform parent, ShopArtSet art, Material material, KitViewConfig look, Loot loot, Cell? envelopeAt, Sprite thingSprite, Cell? thingAt)
        {
            this.loot = loot;
            flySeconds = look.gainSeconds;
            Vector2 at = envelopeAt.HasValue ? new Vector2(envelopeAt.Value.Center.X, envelopeAt.Value.Center.Y) : Vector2.zero;
            float envelopeSize = look.envelopeWidth / EnvelopeUnits;
            envelope = ViewUtil.Quad(parent, "Envelope", art.ui_envelope, material, Color.white, at, Vector2.one * envelopeSize, SortOrder.Envelope);
            envelope.transform.localRotation = Quaternion.Euler(0f, 0f, look.envelopeTilt);
            envelope.enabled = loot != null && loot.EnvelopeWaits;
            Vector2 thingPlace = thingAt.HasValue ? new Vector2(thingAt.Value.Center.X, thingAt.Value.Center.Y) : Vector2.zero;
            thing = ViewUtil.Quad(parent, "Thing", thingSprite, material, Color.white, thingPlace, Vector2.one * envelopeSize, SortOrder.Envelope);
            thing.enabled = loot != null && loot.ThingWaits;
            bill = ViewUtil.Quad(parent, "Bill", art.ui_bill, material, Color.white, Vector2.zero, Vector2.one * (look.billWidth / BillUnits), SortOrder.Shot);
            bill.transform.localRotation = Quaternion.Euler(0f, 0f, look.billTilt);
            bill.enabled = false;
        }

        // A new theft takes the bill over where the last one was.
        public void Fly(BillPath along, Vec2 player)
        {
            path = along;
            flown = 0f;
            bill.enabled = true;
            Put(player);
        }

        public void Refresh(Vec2 player, float dt)
        {
            if (loot != null && envelope.enabled != loot.EnvelopeWaits) envelope.enabled = loot.EnvelopeWaits;
            if (loot != null && thing.enabled != loot.ThingWaits) thing.enabled = loot.ThingWaits;
            if (!bill.enabled) return;
            flown += dt / flySeconds;
            if (flown >= 1f)
            {
                bill.enabled = false;
                return;
            }
            Put(player);
        }

        void Put(Vec2 player)
        {
            Vec2 at = path.At(flown, player);
            bill.transform.localPosition = new Vector3(at.X, at.Y, 0f);
        }
    }
}
