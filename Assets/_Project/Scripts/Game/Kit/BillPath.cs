using System;
using Hidden.Core;

namespace Hidden.Game
{
    // The way a stolen bill flies: out from the guard to rest beside him, then to the player; in cells, with the board's own y.
    public readonly struct BillPath
    {
        readonly Vec2 guard;
        readonly float handHeight;
        readonly float outShare;
        readonly float inShare;

        // Where the bill rests, on the side away from the player.
        public Vec2 Beside { get; }
        // Where the "+N" chip hangs.
        public Vec2 Chip { get; }

        public BillPath(Vec2 guard, Vec2 player, float mapWidth, KitViewConfig look)
        {
            this.guard = guard;
            handHeight = look.handHeight;
            outShare = look.billOutShare;
            inShare = look.billInShare;
            float side = player.X >= guard.X ? -1f : 1f;
            float x = Math.Min(Math.Max(guard.X + side * look.billSide, look.billMargin), mapWidth - look.billMargin);
            Beside = new Vec2(x, guard.Y + look.billRise);
            Chip = new Vec2(x, guard.Y + look.chipRise);
        }

        // The player's place is asked again every frame, since he keeps walking while the bill flies.
        public Vec2 At(float t, Vec2 player)
        {
            t = Math.Min(1f, Math.Max(0f, t));
            var from = new Vec2(guard.X, guard.Y + handHeight);
            float homeStart = 1f - inShare;
            if (t < outShare) return Lerp(from, Beside, t / outShare);
            if (t < homeStart) return Beside;
            return Lerp(Beside, new Vec2(player.X, player.Y + handHeight), (t - homeStart) / inShare);
        }

        static Vec2 Lerp(Vec2 a, Vec2 b, float u) => a + (b - a) * u;
    }
}
