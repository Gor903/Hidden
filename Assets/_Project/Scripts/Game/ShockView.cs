using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The taser's picture: a bolt from the weapon to the chest for a moment, then arcs over the whole body until it is stopped or rebuilt; each segment has a wider glow slip under it.
    public sealed class ShockView
    {
        const float FigureArtUnits = FigureRig.StandingHeight;
        const ulong NoiseSeed = 1;

        readonly SpriteRenderer[] bolt;
        readonly SpriteRenderer[] arcs;
        readonly SpriteRenderer[] boltGlow;
        readonly SpriteRenderer[] arcGlow;
        readonly Vector2[] boltPoints;
        readonly Vector2[] arcPoints;
        readonly Rng rng = new Rng(NoiseSeed);
        readonly AnimConfig anim;
        readonly Color colour;
        readonly float reachX;
        readonly float reachY;
        readonly float stepCells;
        readonly float middleRise;
        Vector2 muzzle;
        Vector2 chest;
        float seconds;
        float boltClock;
        float arcClock;

        public bool Fired { get; private set; }

        // The slip's pivot is its top centre and it is LensSpriteWidth by LensSpriteHeight cells at scale one.
        public ShockView(Transform parent, Sprite slip, Material material, ViewConfig view)
        {
            anim = view.anim;
            colour = view.shock;
            float cell = anim.figureHeight / FigureArtUnits;
            reachX = anim.arcReachX * cell;
            reachY = anim.arcReachY * cell;
            stepCells = anim.arcStepUnits * cell;
            middleRise = (anim.arcMiddleUnits - FigureView.ChestUnits) * cell;
            boltGlow = new SpriteRenderer[anim.boltSegments];
            arcGlow = new SpriteRenderer[anim.arcCount * anim.arcSegments];
            bolt = new SpriteRenderer[anim.boltSegments];
            boltPoints = new Vector2[anim.boltSegments + 1];
            arcs = new SpriteRenderer[anim.arcCount * anim.arcSegments];
            arcPoints = new Vector2[anim.arcCount * (anim.arcSegments + 1)];
            for (int i = 0; i < bolt.Length; i++)
            {
                boltGlow[i] = NewSlip(parent, "GlowBolt" + i, slip, material, view.shockGlow, SortOrder.Shot - 1);
                bolt[i] = NewSlip(parent, "Bolt" + i, slip, material, colour, SortOrder.Shot);
            }
            for (int i = 0; i < arcs.Length; i++)
            {
                arcGlow[i] = NewSlip(parent, "GlowArc" + i, slip, material, view.shockGlow, SortOrder.Shot - 1);
                arcs[i] = NewSlip(parent, "Arc" + i, slip, material, colour, SortOrder.Shot);
            }
        }

        static SpriteRenderer NewSlip(Transform parent, string name, Sprite slip, Material material, Color tint, int order)
        {
            SpriteRenderer r = ViewUtil.Quad(parent, name, slip, material, tint, Vector2.zero, Vector2.one, order);
            r.enabled = false;
            return r;
        }

        public void Fire(Vector2 from, Vector2 to)
        {
            Fired = true;
            seconds = 0f;
            boltClock = 0f;
            arcClock = 0f;
            muzzle = from;
            chest = to;
            RollBolt();
            RollArcs();
            Show();
        }

        public void Stop()
        {
            if (!Fired) return;
            Fired = false;
            for (int i = 0; i < bolt.Length; i++) bolt[i].enabled = boltGlow[i].enabled = false;
            for (int i = 0; i < arcs.Length; i++) arcs[i].enabled = arcGlow[i].enabled = false;
        }

        public void Tick(float dt)
        {
            if (!Fired) return;
            seconds += dt;
            boltClock += dt;
            arcClock += dt;
            if (boltClock >= anim.boltStepSeconds)
            {
                boltClock = 0f;
                RollBolt();
            }
            if (arcClock >= anim.arcStepSeconds)
            {
                arcClock = 0f;
                RollArcs();
            }
            Show();
        }

        void RollBolt()
        {
            int last = boltPoints.Length - 1;
            Vector2 path = chest - muzzle;
            Vector2 side = new Vector2(-path.y, path.x).normalized;
            for (int i = 0; i <= last; i++)
            {
                float jag = i == 0 || i == last ? 0f : rng.Range(-anim.boltJag, anim.boltJag);
                boltPoints[i] = muzzle + path * ((float)i / last) + side * jag;
            }
        }

        // Each arc zigzags in short steps from a random point on the body, and no point leaves the box around the body's middle.
        void RollArcs()
        {
            int stride = anim.arcSegments + 1;
            Vector2 middle = chest + new Vector2(0f, middleRise);
            for (int a = 0; a < anim.arcCount; a++)
            {
                Vector2 at = middle + new Vector2(rng.Range(-reachX, reachX), rng.Range(-reachY, reachY));
                arcPoints[a * stride] = at;
                for (int i = 1; i < stride; i++)
                {
                    at += new Vector2(rng.Range(-stepCells, stepCells), rng.Range(-stepCells, stepCells));
                    at.x = Mathf.Clamp(at.x, middle.x - reachX, middle.x + reachX);
                    at.y = Mathf.Clamp(at.y, middle.y - reachY, middle.y + reachY);
                    arcPoints[a * stride + i] = at;
                }
            }
        }

        void Show()
        {
            bool boltOn = seconds < anim.boltSeconds;
            for (int i = 0; i < bolt.Length; i++)
            {
                bolt[i].enabled = boltOn;
                boltGlow[i].enabled = boltOn;
                if (!boltOn) continue;
                Place(bolt[i], boltPoints[i], boltPoints[i + 1], anim.boltWidth);
                Place(boltGlow[i], boltPoints[i], boltPoints[i + 1], anim.boltWidth * anim.glowWidthScale);
            }
            int stride = anim.arcSegments + 1;
            for (int i = 0; i < arcs.Length; i++)
            {
                arcs[i].enabled = true;
                arcGlow[i].enabled = true;
                int a = i / anim.arcSegments;
                int j = i % anim.arcSegments;
                Place(arcs[i], arcPoints[a * stride + j], arcPoints[a * stride + j + 1], anim.arcWidth);
                Place(arcGlow[i], arcPoints[a * stride + j], arcPoints[a * stride + j + 1], anim.arcWidth * anim.glowWidthScale);
            }
        }

        static void Place(SpriteRenderer slip, Vector2 from, Vector2 to, float width)
        {
            Vector2 d = to - from;
            Transform t = slip.transform;
            t.position = new Vector3(from.x, from.y, 0f);
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
            t.localScale = new Vector3(width / FigureView.LensSpriteWidth, d.magnitude / FigureView.LensSpriteHeight, 1f);
        }
    }
}
