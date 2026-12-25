using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The aim's dots, the bottles in the air and what they leave; sprites are made up front or with their flight, so a frame allocates nothing.
    public sealed class ThrowView
    {
        const float FullCircle = 360f;
        // The bottle's art is this many units tall, the ring and the shard this many wide.
        const float BottleUnits = 40f;
        const float RingUnits = 32f;
        const float ShardUnits = 18f;
        const int Rings = 3;

        // One bottle and its crash.
        sealed class Throw
        {
            public SpriteRenderer Bottle;
            public SpriteRenderer[] Ring;
            public SpriteRenderer[] Shard;
            public int Landings;
            public float Seconds;
            public bool Crashed;
        }

        readonly Transform parent;
        readonly ShopArtSet art;
        readonly Material material;
        readonly KitViewConfig look;
        readonly SpriteRenderer[] dots;
        readonly SpriteRenderer mark;
        readonly List<Throw> throws = new List<Throw>();

        public bool Aiming => mark.enabled;
        // Seconds since the last crash, or negative while there is none to show.
        public float CrashSeconds { get; private set; } = -1f;
        public Vec2 CrashAt { get; private set; }

        public ThrowView(Transform parent, Sprite disc, ShopArtSet art, Material material, ViewConfig view)
        {
            this.parent = parent;
            this.art = art;
            this.material = material;
            look = view.kit;
            dots = new SpriteRenderer[look.aimDots];
            for (int i = 0; i < dots.Length; i++)
                dots[i] = ViewUtil.Quad(parent, "AimDot" + i, disc, material, look.aim, Vector2.zero, Vector2.one * look.dotDiameter, SortOrder.Shot);
            float size = look.markWidth / RingUnits;
            mark = ViewUtil.Quad(parent, "AimMark", art.ui_ring, material, look.aim, Vector2.zero, new Vector2(size, size * look.squash), SortOrder.Shot);
            HideAim();
        }

        public void ShowAim(Vec2 from, Vec2 to)
        {
            var arc = new ThrowArc(from, to, look.handHeight, look.risePerCell);
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].enabled = true;
                Put(dots[i], arc.At((i + 0.5f) / dots.Length));
            }
            mark.enabled = true;
            Put(mark, to);
        }

        public void HideAim()
        {
            if (!mark.enabled) return;
            for (int i = 0; i < dots.Length; i++) dots[i].enabled = false;
            mark.enabled = false;
        }

        public void Refresh(IReadOnlyList<Flight> flights, float dt)
        {
            CrashSeconds = -1f;
            for (int i = 0; i < flights.Count; i++)
            {
                if (i == throws.Count) throws.Add(NewThrow(i));
                Refresh(throws[i], flights[i], dt);
            }
        }

        void Refresh(Throw t, Flight flight, float dt)
        {
            t.Bottle.enabled = flight.Flying;
            t.Seconds += dt;
            if (flight.Flying)
            {
                Put(t.Bottle, new ThrowArc(flight.From, flight.To, look.handHeight, look.risePerCell).At(flight.Progress));
                t.Bottle.transform.localRotation = Quaternion.Euler(0f, 0f, -look.spinDegreesPerSecond * t.Seconds % FullCircle);
            }
            if (flight.Landings != t.Landings)
            {
                t.Landings = flight.Landings;
                t.Seconds = 0f;
                t.Crashed = true;
            }
            if (t.Crashed && (flight.Flying || t.Seconds >= look.crashSeconds))
            {
                t.Crashed = false;
                for (int i = 0; i < t.Ring.Length; i++) t.Ring[i].enabled = false;
                for (int i = 0; i < t.Shard.Length; i++) t.Shard[i].enabled = false;
            }
            if (t.Crashed) ShowCrash(t, flight.To);
        }

        void ShowCrash(Throw t, Vec2 at)
        {
            if (CrashSeconds < 0f || t.Seconds < CrashSeconds)
            {
                CrashSeconds = t.Seconds;
                CrashAt = at;
            }
            float left = 1f - t.Seconds / look.crashSeconds;
            float spread = Mathf.Clamp01(t.Seconds / look.shardFlySeconds);
            for (int i = 0; i < t.Ring.Length; i++)
            {
                t.Ring[i].enabled = true;
                Color c = look.noise;
                c.a = (look.ringAlpha - look.ringFade * i) * left;
                t.Ring[i].color = c;
                float size = look.ringWidth * (1f + look.ringGrow * i) * spread / RingUnits;
                t.Ring[i].transform.localScale = new Vector3(size, size * look.squash, 1f);
                Put(t.Ring[i], at);
            }
            for (int i = 0; i < t.Shard.Length; i++)
            {
                t.Shard[i].enabled = true;
                Color c = look.shard;
                c.a = left;
                t.Shard[i].color = c;
                float angle = 2f * Mathf.PI * i / t.Shard.Length;
                Put(t.Shard[i], at + new Vec2(Mathf.Cos(angle), Mathf.Sin(angle) * look.squash) * (look.shardSpread * spread));
            }
        }

        Throw NewThrow(int index)
        {
            string name = "Bottle" + index;
            var made = new Throw
            {
                Bottle = ViewUtil.Quad(parent, name, art.kit_bottle, material, Color.white, Vector2.zero, Vector2.one * (look.bottleLength / BottleUnits), SortOrder.Shot),
                Ring = new SpriteRenderer[Rings],
                Shard = new SpriteRenderer[look.shards],
            };
            for (int i = 0; i < made.Ring.Length; i++)
            {
                made.Ring[i] = ViewUtil.Quad(parent, name + "Ring" + i, art.ui_ring, material, look.noise, Vector2.zero, Vector2.zero, SortOrder.Shot - 1);
                made.Ring[i].enabled = false;
            }
            for (int i = 0; i < made.Shard.Length; i++)
            {
                made.Shard[i] = ViewUtil.Quad(parent, name + "Shard" + i, art.kit_shard, material, look.shard, Vector2.zero, Vector2.one * (look.shardLength / ShardUnits), SortOrder.Shot);
                made.Shard[i].transform.localRotation = Quaternion.Euler(0f, 0f, FullCircle * i / made.Shard.Length);
                made.Shard[i].enabled = false;
            }
            return made;
        }

        static void Put(SpriteRenderer sprite, Vec2 at) => sprite.transform.localPosition = new Vector3(at.X, at.Y, 0f);
    }
}
