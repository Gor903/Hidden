using Hidden.Core;

namespace Hidden.Game
{
    // The drawn path of a throw: it leaves the hand, rises with the distance and comes down on the floor; the rule only knows its two ends.
    public readonly struct ThrowArc
    {
        readonly Vec2 hand;
        readonly Vec2 top;
        readonly Vec2 floor;

        public ThrowArc(Vec2 feet, Vec2 floor, float handHeight, float risePerCell)
        {
            hand = feet + new Vec2(0f, handHeight);
            this.floor = floor;
            top = Vec2.Lerp(hand, floor, 0.5f) + new Vec2(0f, risePerCell * Vec2.Distance(feet, floor));
        }

        public Vec2 At(float t) => Vec2.Lerp(Vec2.Lerp(hand, top, t), Vec2.Lerp(top, floor, t), t);
    }
}
