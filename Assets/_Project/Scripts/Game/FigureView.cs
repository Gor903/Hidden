using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hidden.Game
{
    // One person drawn as jointed sprite parts: it only sets transforms, sprites and colours each frame, so a frame allocates nothing.
    public sealed class FigureView
    {
        const float BadgeX = 16f;
        const float BadgeY = 89f;
        const float BadgeSpriteUnits = 16f;
        const float DustNearUnits = 18f;
        const float DustFarUnits = 25f;
        const float DustNearRadius = 3f;
        const float DustFarRadius = 2f;
        const float DustHeightUnits = 3f;
        const float OutlineShiftUnits = 8f;
        const int OutlineOrder = -1;
        const Facing4 NeverShown = (Facing4)(-1);
        const int GunOrder = 1;
        // Above the chain, which is worn on the same torso.
        const int StainOrder = 2;
        // Over the hand and everything worn on it.
        const int HeldOrder = 4;
        const float CapX = 64f;
        const float CapY = 4f;
        const float CapFrom = 74f;
        const float CapTilt = 24f;
        internal const float ChestUnits = 45f;
        internal const float LensSpriteWidth = 4f;
        internal const float LensSpriteHeight = 2f;
        const float HandUnits = 22f;
        const float BarrelLength = 14f;
        const float BarrelWidth = 4f;
        const float GripLength = 8f;
        const float GripWidth = 4f;
        const float StainX = 2f;
        const float StainY = 13f;
        const float TaserLength = 9f;
        const float TaserWidth = 6f;
        const float BrightnessEpsilon = 1e-3f;

        readonly Transform root;
        readonly SpriteRenderer[] parts = new SpriteRenderer[FigureRig.PartCount];
        readonly PartPlacement[] placements = new PartPlacement[FigureRig.PartCount];
        // The worn layers over the body, by WearLayer; empty on the officer.
        readonly SpriteRenderer[] worn;
        readonly Transform[] wornTransforms;
        readonly HeadKind[] wornViews;
        readonly SpriteRenderer outline;
        readonly SpriteRenderer blob;
        readonly SpriteRenderer ring;
        readonly SpriteRenderer badge;
        readonly SpriteRenderer barrel;
        readonly SpriteRenderer grip;
        readonly SpriteRenderer held;
        readonly SpriteRenderer stain;
        readonly SpriteRenderer pool;
        readonly Transform stainTransform;
        readonly Transform poolTransform;
        readonly Transform barrelTransform;
        readonly SpriteRenderer[] dust = new SpriteRenderer[2];
        readonly Transform outlineTransform;
        readonly Transform badgeTransform;
        readonly Transform[] dustTransforms = new Transform[2];
        readonly SortingGroup group;
        readonly FigureArtSet set;
        readonly ViewConfig view;
        readonly AnimConfig anim;
        readonly bool torch;
        readonly float unit;
        SpriteRenderer cap;
        DressedArt dressed;
        KitItem heldItem;
        Facing4 shownFacing = NeverShown;
        int shownHeadTurn = int.MinValue;
        BadgeKind shownBadge = (BadgeKind)(-1);
        float shownBrightness = -1f;

        FigureView(Transform parent, string name, FigureArtSet set, DressedArt dressed, bool torch, Sprite disc, Material material,
            ViewConfig view, float ringDiameter)
        {
            this.set = set;
            this.dressed = dressed;
            this.torch = torch;
            this.view = view;
            anim = view.anim;
            unit = anim.figureHeight / FigureRig.StandingHeight;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            root = go.transform;

            blob = ViewUtil.Quad(root, "Blob", disc, material, new Color(0f, 0f, 0f, anim.blobAlpha), Vector2.zero,
                new Vector2(anim.blobWidth, anim.blobWidth * anim.ringSquash), SortOrder.Blob);
            ring = ViewUtil.Quad(root, "Ring", disc, material, Color.clear, Vector2.zero,
                new Vector2(ringDiameter, ringDiameter * anim.ringSquash), SortOrder.Ring);
            for (int i = 0; i < dust.Length; i++)
            {
                dust[i] = ViewUtil.Quad(root, "Dust" + i, disc, material, Color.clear, Vector2.zero, Vector2.one, SortOrder.Dust);
                dustTransforms[i] = dust[i].transform;
            }
            badge = ViewUtil.Quad(root, "Badge", set.badgeQuestion, material, Color.white, Vector2.zero, Vector2.zero, SortOrder.Badge);
            badgeTransform = badge.transform;
            badge.enabled = false;

            var figure = new GameObject("Figure");
            figure.transform.SetParent(root, false);
            figure.transform.localScale = new Vector3(unit, unit, 1f);
            group = figure.AddComponent<SortingGroup>();
            outline = ViewUtil.Quad(figure.transform, "Outline", set.hideOutline, material, Color.clear, Vector2.zero, Vector2.one, OutlineOrder);
            outlineTransform = outline.transform;
            outline.enabled = false;
            for (int i = 0; i < parts.Length; i++)
                parts[i] = ViewUtil.Quad(figure.transform, ((FigurePart)i).ToString(), null, material, Color.white, Vector2.zero, Vector2.one, 0);
            parts[(int)FigurePart.Lens].enabled = torch;
            worn = new SpriteRenderer[torch ? 0 : WearRig.LayerCount];
            wornTransforms = new Transform[worn.Length];
            wornViews = new HeadKind[worn.Length];
            for (int i = 0; i < worn.Length; i++)
            {
                worn[i] = ViewUtil.Quad(figure.transform, ((WearLayer)i).ToString(), null, material, Color.white, Vector2.zero, Vector2.one, 0);
                wornTransforms[i] = worn[i].transform;
                worn[i].enabled = false;
            }
            if (!torch)
            {
                // The wound is on the torso so it falls with the body; the pool lies on the floor under the root.
                stain = ViewUtil.Quad(parts[(int)FigurePart.Torso].transform, "Stain", disc, material, view.bloodStain,
                    new Vector2(StainX, StainY), Vector2.zero, 0);
                pool = ViewUtil.Quad(root, "Pool", disc, material, view.bloodPool, Vector2.zero, Vector2.zero, SortOrder.Pool);
                stainTransform = stain.transform;
                poolTransform = pool.transform;
                stain.enabled = false;
                pool.enabled = false;
                held = ViewUtil.Quad(figure.transform, "Held", null, material, Color.white, Vector2.zero, Vector2.one, 0);
                held.enabled = false;
                return;
            }

            // The gun is two plain white slips of the atlas on the free arm, so it swings, mirrors and foreshortens with it.
            Transform hand = parts[(int)FigurePart.FarArm].transform;
            barrel = ViewUtil.Quad(hand, "Barrel", set.lens, material, view.gun, new Vector2(0f, -HandUnits),
                new Vector2(BarrelWidth / LensSpriteWidth, BarrelLength / LensSpriteHeight), 0);
            grip = ViewUtil.Quad(hand, "Grip", set.lens, material, view.gun, new Vector2(GripLength / 2f, -HandUnits),
                new Vector2(GripLength / LensSpriteWidth, GripWidth / LensSpriteHeight), 0);
            barrelTransform = barrel.transform;
            barrel.enabled = false;
            grip.enabled = false;
        }

        public static FigureView Create(Transform parent, string name, FigureArtSet set, DressedArt dressed, bool torch, Sprite disc,
            Material material, ViewConfig view, float ringDiameter) =>
            new FigureView(parent, name, set, dressed, torch, disc, material, view, ringDiameter);

        // World points for a shot's two ends; the muzzle is only there on a figure that carries a gun.
        public Vector2 Muzzle => barrelTransform.TransformPoint(new Vector3(0f, -LensSpriteHeight, 0f));

        // The working end of the item in the prisoner's hand, in the pose of the last frame.
        public Vector2 ItemTip
        {
            get
            {
                HandRig.Tip(heldItem, HandRig.Place(heldItem, placements[(int)FigurePart.NearArm]), out float x, out float y);
                return held.transform.parent.TransformPoint(new Vector3(x, y, 0f));
            }
        }

        public bool Holding => held.enabled;

        // What his hand holds the next time it is raised.
        public void Hold(KitItem item, Sprite sprite)
        {
            heldItem = item;
            held.sprite = sprite;
        }

        // The cap flies off the head to the floor beside it; share is how far the fall has come.
        public void LoseCap(Sprite sprite, Material material, float share, bool toLeft)
        {
            if (cap == null) cap = ViewUtil.Quad(root, "Cap", sprite, material, Color.white, Vector2.zero, new Vector2(unit, unit), SortOrder.Pool);
            float side = toLeft ? -1f : 1f;
            cap.transform.localPosition = new Vector3(side * CapX * share * unit, Mathf.Lerp(CapFrom, CapY, share * share) * unit, 0f);
            cap.transform.localRotation = Quaternion.Euler(0f, 0f, -side * CapTilt * share);
        }

        // Shows at once on a figure already drawn, in the pose and shade of its last frame.
        public void Dress(DressedArt next)
        {
            dressed = next;
            if (shownFacing == NeverShown) return;
            Facing4 facing = shownFacing;
            shownFacing = NeverShown;
            Rebuild(facing, shownHeadTurn);
            PlaceWorn(facing);
        }

        // The weapon is fixed for a life, so it is set once when the figures are built.
        public void Carry(Weapon weapon)
        {
            if (!torch) return;
            bool taser = weapon == Weapon.Taser;
            Color colour = taser ? view.taser : view.gun;
            barrel.color = colour;
            grip.color = colour;
            float length = taser ? TaserLength : BarrelLength;
            float width = taser ? TaserWidth : BarrelWidth;
            barrelTransform.localScale = new Vector3(width / LensSpriteWidth, length / LensSpriteHeight, 1f);
        }

        // Seconds since a bullet hit, or negative for none: the stain grows first and the pool starts once he is down.
        public void Bleed(float seconds)
        {
            if (torch) return;
            bool bleeding = seconds >= 0f;
            stain.enabled = bleeding;
            pool.enabled = bleeding && seconds > anim.downSeconds;
            if (!bleeding) return;

            float stainSize = anim.stainUnits * Mathf.Clamp01(seconds / anim.stainSeconds);
            stainTransform.localScale = new Vector3(stainSize, stainSize, 1f);

            float u = Mathf.Clamp01((seconds - anim.downSeconds) / anim.poolSeconds);
            float width = anim.poolWidth * u * u * (3f - 2f * u);
            poolTransform.localScale = new Vector3(width, width * anim.ringSquash, 1f);
            poolTransform.position = new Vector3(stainTransform.position.x, root.position.y, 0f);
        }

        public Vector2 Chest => root.position + new Vector3(0f, ChestUnits * unit, 0f);

        public void Place(Vec2 position, float mapHeight)
        {
            root.localPosition = new Vector3(position.X, position.Y, 0f);
            group.sortingOrder = SortOrder.FigureAt(position.Y, mapHeight);
        }

        // Pose, tint, dust and badge for this frame; the dust trails the sim's exact facing, not the quantised drawn view.
        public void Apply(FigureAnimator animator, BadgeState badgeState, float facingDegrees, Color ringColor, Color lensColor)
        {
            FigurePose pose = animator.Pose;
            Facing4 facing = animator.Facing;
            FigureRig.Solve(pose, facing, anim, placements);
            Rebuild(facing, pose.HeadTurn);

            for (int i = 0; i < parts.Length; i++)
            {
                PartPlacement p = placements[i];
                Transform t = parts[i].transform;
                t.localPosition = new Vector3(p.X, p.Y, 0f);
                t.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
                t.localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
            }

            PlaceWorn(facing);
            PlaceHeld(animator.Arm.Holds);
            Tint(animator.HideAmount, lensColor);
            ring.color = ringColor;
            ShowGun(animator.Clip == FigureClip.Aim);
            ShowDust(animator, facingDegrees);
            ShowBadge(badgeState);
        }

        void Rebuild(Facing4 facing, int headTurn)
        {
            if (facing == shownFacing && headTurn == shownHeadTurn) return;
            shownFacing = facing;
            shownHeadTurn = headTurn;

            HeadKind head = FigureRig.HeadSprite(facing, headTurn, out _);
            for (int i = 0; i < parts.Length; i++)
                parts[i].sprite = i == (int)FigurePart.Lens ? set.lens : dressed.body.Part((FigurePart)i, facing, head);

            FigurePart[] order = FigureRig.DrawOrder(facing);
            for (int rank = 0; rank < order.Length; rank++) parts[(int)order[rank]].sortingOrder = rank * WearRig.OrdersPerPart;
            if (!torch)
            {
                stain.sortingOrder = parts[(int)FigurePart.Torso].sortingOrder + StainOrder;
                held.sortingOrder = parts[(int)FigurePart.NearArm].sortingOrder + HeldOrder;
            }
            if (torch)
            {
                int gunOrder = parts[(int)FigurePart.FarArm].sortingOrder + GunOrder;
                barrel.sortingOrder = gunOrder;
                grip.sortingOrder = gunOrder;
            }

            for (int i = 0; i < worn.Length; i++)
            {
                var layer = (WearLayer)i;
                Sprite sprite = WearRig.TryView(layer, facing, headTurn, out wornViews[i]) ? dressed.layers[i].In(wornViews[i]) : null;
                worn[i].sprite = sprite;
                worn[i].enabled = sprite != null;
                worn[i].sortingOrder = parts[(int)WearRig.PartOf(layer, facing)].sortingOrder + WearRig.OrderOffset(layer);
            }

            float shift = facing == Facing4.Left ? -OutlineShiftUnits : facing == Facing4.Right ? OutlineShiftUnits : 0f;
            outlineTransform.localPosition = new Vector3(shift, 0f, 0f);
        }

        void PlaceHeld(bool holds)
        {
            if (torch) return;
            held.enabled = holds;
            if (!holds) return;
            PartPlacement p = HandRig.Place(heldItem, placements[(int)FigurePart.NearArm]);
            Transform t = held.transform;
            t.localPosition = new Vector3(p.X, p.Y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
            t.localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
        }

        void PlaceWorn(Facing4 facing)
        {
            for (int i = 0; i < worn.Length; i++)
            {
                PartPlacement p = WearRig.Place((WearLayer)i, facing, wornViews[i], placements);
                wornTransforms[i].localPosition = new Vector3(p.X, p.Y, 0f);
                wornTransforms[i].localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
                wornTransforms[i].localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
            }
        }

        // Hidden darkens the whole figure rather than fading it, since overlapping see-through parts would show seams.
        void Tint(float hide, Color lensColor)
        {
            float brightness = Mathf.Lerp(1f, anim.hiddenBrightness, hide);
            if (Math.Abs(brightness - shownBrightness) > BrightnessEpsilon)
            {
                shownBrightness = brightness;
                var tint = new Color(brightness, brightness, brightness, 1f);
                for (int i = 0; i < parts.Length; i++) parts[i].color = tint;
                for (int i = 0; i < worn.Length; i++) worn[i].color = tint;
                if (!torch) held.color = tint;
            }
            if (torch) parts[(int)FigurePart.Lens].color = lensColor;

            Color o = view.hideOutline;
            outline.color = new Color(o.r, o.g, o.b, anim.hideOutlineAlpha * hide);
            outline.enabled = hide > 0f;
        }

        void ShowGun(bool drawn)
        {
            if (!torch) return;
            barrel.enabled = drawn;
            grip.enabled = drawn;
        }

        void ShowDust(FigureAnimator animator, float facingDegrees)
        {
            float u = animator.Clip == FigureClip.Run ? (animator.Phase * 2f % 1f) / anim.dustShare : 1f;
            bool visible = u < 1f;
            float radians = facingDegrees * Mathf.Deg2Rad;
            var behind = new Vector2(-Mathf.Cos(radians), -Mathf.Sin(radians));
            float drift = anim.dustDriftUnits * u;
            Color c = view.dust;
            c.a = visible ? anim.dustAlpha * (1f - u) : 0f;
            PlaceDust(0, behind, DustNearUnits + drift, DustNearRadius, c, visible);
            PlaceDust(1, behind, DustFarUnits + drift, DustFarRadius, c, visible);
        }

        void PlaceDust(int i, Vector2 behind, float units, float radius, Color color, bool visible)
        {
            dust[i].enabled = visible;
            if (!visible) return;
            dust[i].color = color;
            dustTransforms[i].localPosition = new Vector3(behind.x * units * unit, behind.y * units * unit + DustHeightUnits * unit, 0f);
            float diameter = 2f * radius * unit;
            dustTransforms[i].localScale = new Vector3(diameter, diameter, 1f);
        }

        void ShowBadge(BadgeState state)
        {
            if (state.Kind != shownBadge)
            {
                shownBadge = state.Kind;
                if (state.Kind != BadgeKind.None) badge.sprite = state.Kind == BadgeKind.Alert ? set.badgeAlert : set.badgeQuestion;
            }
            float size = anim.badgeDiameter * state.Scale / BadgeSpriteUnits;
            badge.enabled = state.Kind != BadgeKind.None && size > 0f;
            badgeTransform.localPosition = new Vector3(BadgeX * unit, BadgeY * unit, 0f);
            badgeTransform.localScale = new Vector3(size, size, 1f);
        }
    }
}
