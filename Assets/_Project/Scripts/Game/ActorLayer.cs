using System;
using Hidden.Core;
using UnityEngine;
using Pose = Hidden.Core.Pose;

namespace Hidden.Game
{
    // Turns one attempt's sim state into figures, cameras and cones; it reads the sim and never changes it.
    public sealed class ActorLayer : MonoBehaviour
    {
        const float FaceUp = 90f;
        const float FaceDown = -90f;
        const float FaceRight = 0f;
        const float FaceLeft = 180f;
        const float MovedEpsilon = 1e-4f;

        [SerializeField] HiddenConfig config;
        [SerializeField] FigureArtSet art;
        [SerializeField] ShopArtSet itemArt;
        [SerializeField] Sprite disc;
        [SerializeField] Material spriteMaterial;
        [SerializeField] Material coneMaterial;

        // What a person needs between frames: the sim gives positions, and speed and turning are read off their change.
        sealed class Person
        {
            public FigureView View;
            public FigureAnimator Animator;
            public BadgeState Badge;
            public Vec2 Last;
            public float LastFacing;
            public float AlertSeconds;
            public OfficerState LastState;
            public float DownSeconds;
        }

        // One enemy's drawn zones; the wings are the periphery either side of the focus, null when the enemy has none.
        sealed class SightView
        {
            public ConeView Focus;
            public ConeView LeftWing;
            public ConeView RightWing;
        }

        Person player;
        Person[] officers;
        SightView[] officerSights;
        CameraView[] cameraViews;
        SightView[] cameraSights;
        PieView[] pies;
        PieView[] cameraPies;
        // Made by the first shock on that guard, since most runs have none.
        ShockView[] officerShocks;
        ShotView shot;
        ShotView playerShot;
        NoiseRings shotNoise;
        SmokeView smoke;
        ShockView shock;
        Weapon weapon;
        DressedArt dressed;
        DressedArt knockedOut;
        float shotSeconds;
        float shotNoiseSeconds;
        Vec2 shotFrom;
        // The tap whose bolt or bullet leaves on the next frame, once the arm is up.
        KitItem used;
        int usedOn = -1;
        float turnedTo;
        float mapHeight;
        float mapWidth;

        // Read-only windows for the tests that check the sim's state reaches the picture.
        public FigureClip PlayerClip => player.Animator.Clip;

        public ThrowView Thrown { get; private set; }

        public LootView Looted { get; private set; }

        public bool PieShown(int index) => pies[index].Shown;

        public bool CameraPieShown(int index) => cameraPies[index].Shown;

        public ItemGesture PlayerGesture => player.Animator.Arm.Gesture;

        public FigureClip OfficerClip(int index) => officers[index].Animator.Clip;

        // Stays on through lost lives and new levels, and shows on the player already standing there.
        public void Wear(Look look)
        {
            dressed = art.prisoner.Dress(look);
            player?.View.Dress(dressed);
        }

        public void Bind(StealthSim sim, GeneratedLevel level, Weapon weapon, Loot loot = null)
        {
            ViewUtil.DiscardChildren(transform);
            ViewConfig view = config.view;
            mapHeight = level.Map.Height;
            mapWidth = level.Map.Width;
            this.weapon = weapon;
            shotSeconds = 0f;
            shotNoiseSeconds = float.MaxValue;
            usedOn = -1;
            knockedOut = DressedArt.Plain(art.officer.WithHead(itemArt.guard_headOut));

            officers = new Person[sim.Officers.Count];
            officerSights = new SightView[officers.Length];
            pies = new PieView[officers.Length];
            officerShocks = new ShockView[officers.Length];
            cameraViews = new CameraView[sim.Cameras.Count];
            cameraSights = new SightView[cameraViews.Length];
            cameraPies = new PieView[cameraViews.Length];

            DressedArt uniform = DressedArt.Plain(art.officer);
            int o = 0;
            int c = 0;
            for (int i = 0; i < level.Enemies.Count; i++)
            {
                EnemySpec enemy = level.Enemies[i];
                if (enemy.Kind == EnemyKind.Patrol)
                {
                    officerSights[o] = NewSight("Officer", o, level.Map, enemy.View, sim.Smoke);
                    Vec2 start = sim.Officers[o].Pose.Position;
                    officers[o] = NewPerson("Officer" + o, uniform, true, view.ringDiameter, start, sim.Officers[o].Pose.Facing);
                    officers[o].View.Carry(weapon);
                    pies[o] = PieView.Create(transform, "Pie" + o, disc, spriteMaterial, coneMaterial, view, new Vector2(view.kit.pieX, view.kit.pieY));
                    if (sim.Officers[o].State == OfficerState.Down) LieAlready(officers[o], sim.Officers[o].Pose.Facing);
                    o++;
                }
                else
                {
                    cameraSights[c] = NewSight("Camera", c, level.Map, enemy.View, sim.Smoke);
                    cameraViews[c] = CameraView.Create(transform, "Camera" + c, art, disc, spriteMaterial, view);
                    cameraPies[c] = PieView.Create(transform, "CameraPie" + c, disc, spriteMaterial, coneMaterial, view, new Vector2(0f, view.kit.cameraPieY));
                    c++;
                }
            }

            shot = new ShotView(transform, disc, spriteMaterial, view);
            playerShot = new ShotView(transform, disc, spriteMaterial, view, "Player");
            shotNoise = new NoiseRings(transform, "Shot", itemArt.ui_ring, spriteMaterial, view.kit, view.kit.shotNoise, view.kit.shotNoiseWidth);
            smoke = new SmokeView(transform, disc, spriteMaterial, view.kit);
            Thrown = new ThrowView(transform, disc, itemArt, spriteMaterial, view);
            shock = new ShockView(transform, art.lens, spriteMaterial, view);
            Looted = new LootView(transform, itemArt, spriteMaterial, view.kit, loot, level.Envelope);
            if (dressed == null) dressed = art.prisoner.Dress(Look.Default);
            player = NewPerson("Player", dressed, false, 2f * config.stealth.move.radius, sim.PlayerPosition, FaceUp);
            Refresh(sim, 0f);
        }

        Person NewPerson(string name, DressedArt character, bool torch, float ringDiameter, Vec2 at, float facing)
        {
            var person = new Person
            {
                View = FigureView.Create(transform, name, art, character, torch, disc, spriteMaterial, config.view, ringDiameter),
                Animator = new FigureAnimator(config.view.anim, torch),
                Badge = new BadgeState(config.view.anim),
                Last = at,
                LastFacing = facing,
            };
            person.Animator.Reset(FacingPicker.Nearest(facing));
            return person;
        }

        // The zones meet edge to edge instead of overlapping, because green over orange blends to mud.
        SightView NewSight(string who, int index, GridMap map, ViewField field, Smoke smoke)
        {
            var sight = new SightView { Focus = NewCone(who + "Cone" + index, map, field.Focus, SortOrder.Cone, 0f, smoke) };
            if (!field.HasPeripheral) return sight;
            float halfWing = (field.Peripheral.HalfAngle - field.Focus.HalfAngle) / 2f;
            float turn = field.Focus.HalfAngle + halfWing;
            var wing = new ViewCone(halfWing, field.Peripheral.Range);
            sight.LeftWing = NewCone(who + "LeftWing" + index, map, wing, SortOrder.Periphery, turn, smoke);
            sight.RightWing = NewCone(who + "RightWing" + index, map, wing, SortOrder.Periphery, -turn, smoke);
            return sight;
        }

        ConeView NewCone(string name, GridMap map, ViewCone cone, int order, float turn, Smoke smoke)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<ConeView>();
            view.Setup(map, cone, config.view.raysPerCone, coneMaterial, order, turn, smoke);
            return view;
        }

        // A guard who sees nothing shows no zones.
        static void HideSight(SightView sight)
        {
            sight.Focus.Hide();
            if (sight.LeftWing == null) return;
            sight.LeftWing.Hide();
            sight.RightWing.Hide();
        }

        static void DrawSight(SightView sight, Pose pose, bool alarmed, ViewConfig view)
        {
            sight.Focus.Draw(pose, WithAlpha(alarmed ? view.alert : view.focusZone, view.coneAlpha));
            if (sight.LeftWing == null) return;
            Color wing = WithAlpha(alarmed ? view.alert : view.peripheryZone, view.peripheryAlpha);
            sight.LeftWing.Draw(pose, wing);
            sight.RightWing.Draw(pose, wing);
        }

        // The arm goes back with the item for as long as this is called every frame.
        public void Aim(KitItem item, Vec2 to)
        {
            player.View.Hold(item, itemArt.Of(item));
            player.Animator.Arm.Start(ItemGesture.Aim);
            TurnTo(to);
        }

        public void StopAiming() => player.Animator.Arm.StopAiming();

        public void Throw(Vec2 to)
        {
            player.Animator.Arm.Start(ItemGesture.Throw);
            TurnTo(to);
        }

        // A tapped item that worked; the guard is the one it reached, or -1 for the jammer.
        public void Use(KitItem item, int guard)
        {
            player.View.Hold(item, itemArt.Of(item));
            player.Animator.Arm.Start(guard >= 0 ? ItemGesture.Point : ItemGesture.Press);
            if (guard < 0) return;
            used = item;
            usedOn = guard;
            TurnTo(officers[guard].Last);
        }

        // A guard robbed: the bill leaves him and he is reached for, unless another gesture is under way.
        public BillPath Rob(int guard)
        {
            Vec2 from = officers[guard].Last;
            var path = new BillPath(from, player.Last, mapWidth, config.view.kit);
            Looted.Fly(path, player.Last);
            if (player.Animator.Arm.Gesture == ItemGesture.None)
            {
                player.Animator.Arm.Start(ItemGesture.Reach);
                TurnTo(from);
            }
            return path;
        }

        // The envelope is gone from the floor the moment it is taken.
        public void TakeEnvelope() => Looted.Refresh(player.Last, 0f);

        void TurnTo(Vec2 to)
        {
            turnedTo = Vec2.Distance(to, player.Last) > MovedEpsilon ? (to - player.Last).AngleDegrees : player.LastFacing;
        }

        // The bolt or the bullet, from the item in the raised hand to the guard's chest; a knife sends nothing.
        void ShowUse()
        {
            if (usedOn < 0) return;
            Vector2 chest = officers[usedOn].View.Chest;
            if (used == KitItem.Shock)
            {
                if (officerShocks[usedOn] == null) officerShocks[usedOn] = new ShockView(transform, art.lens, spriteMaterial, config.view);
                officerShocks[usedOn].Fire(player.View.ItemTip, chest);
            }
            else if (used == KitItem.Gun)
            {
                playerShot.Fire(player.View.ItemTip, chest);
                shotNoiseSeconds = 0f;
                shotFrom = player.Last;
            }
            usedOn = -1;
        }

        // He fell in an earlier life, so he is not seen falling again.
        void LieAlready(Person p, float facing)
        {
            p.Animator.Settle(FigureClip.Fallen, SideOf(facing), config.view.anim.downSeconds);
            p.DownSeconds = config.view.anim.downSeconds;
        }

        // He tips over toward whichever side he was heading.
        static float SideOf(float facing) => Math.Abs(Angles.Wrap(facing)) <= FaceUp ? FaceRight : FaceLeft;

        // dt is the frame's clamped time; it keeps running after the outcome so the end poses still move behind the panel.
        public void Refresh(StealthSim sim, float dt)
        {
            ViewConfig view = config.view;
            AnimConfig anim = view.anim;

            shot.Tick(dt);
            playerShot.Tick(dt);
            shotNoiseSeconds += dt;
            shock.Tick(dt);
            smoke.Refresh(sim.Smoke.Clouds);
            Thrown.Refresh(sim.Flights, dt);
            RefreshPlayer(sim, anim, view, dt);
            Looted.Refresh(sim.PlayerPosition, dt);
            ShowUse();
            shotNoise.Show(shotFrom, shotNoiseSeconds);

            for (int i = 0; i < officers.Length; i++)
            {
                Officer officer = sim.Officers[i];
                Color state = OfficerColor(officer.State, view);
                RefreshOfficer(officers[i], officer, sim, state, anim, view, dt);
                if (officer.Stopped) HideSight(officerSights[i]);
                else DrawSight(officerSights[i], officer.Pose, officer.State == OfficerState.Alert, view);
                pies[i].Show(officer.Pose.Position, officer.StopLeft, StoppedColor(officer.State, view.kit));
                if (officerShocks[i] == null) continue;
                if (officer.State == OfficerState.Frozen) officerShocks[i].Tick(dt);
                else officerShocks[i].Stop();
            }

            for (int i = 0; i < cameraViews.Length; i++)
            {
                WallCamera camera = sim.Cameras[i];
                CameraMood mood = sim.Jammed ? CameraMood.Off : MoodOf(camera);
                cameraViews[i].Refresh(camera.Pose.Position, camera.Pose.Facing, mood, dt);
                if (sim.Jammed) HideSight(cameraSights[i]);
                else DrawSight(cameraSights[i], camera.Pose, camera.Alarmed, view);
                cameraPies[i].Show(camera.Pose.Position, sim.JamLeft, view.kit.frozen);
            }
        }

        void RefreshPlayer(StealthSim sim, AnimConfig anim, ViewConfig view, float dt)
        {
            Person p = player;
            Vec2 at = sim.PlayerPosition;
            float distance = Vec2.Distance(at, p.Last);
            float facing = p.LastFacing;
            if (distance > MovedEpsilon) facing = (at - p.Last).AngleDegrees;
            if (sim.Outcome != Outcome.Playing) p.Animator.Arm.Start(ItemGesture.None);
            if (p.Animator.Arm.Turns) facing = turnedTo;
            // Once the attempt ends the figure turns to the viewer, whom the panel is about to address.
            if (sim.Outcome != Outcome.Playing) facing = FaceDown;
            // A shock keeps him on his feet.
            if (sim.Outcome == Outcome.Shot && weapon == Weapon.Gun) facing = SideOf(p.LastFacing);
            float speed = dt > 0f ? distance / dt : 0f;

            FigureClip clip = ClipPicker.Player(sim.Outcome, weapon, sim.Stance, sim.Hidden, speed, anim);
            p.Animator.Tick(clip, facing, distance, 0f, dt);
            p.Badge.Tick(BadgeKind.None, dt);
            p.Last = at;
            p.LastFacing = facing;

            bool bleeding = sim.Outcome == Outcome.Shot && weapon == Weapon.Gun;
            if (bleeding) shotSeconds += dt;

            Color ring = Color.Lerp(view.player, view.hideOutline, p.Animator.HideAmount);
            p.View.Place(at, mapHeight);
            p.View.Apply(p.Animator, p.Badge, facing, WithAlpha(ring, anim.playerRingAlpha), Color.white);
            p.View.Bleed(bleeding ? shotSeconds : -1f);
        }

        void RefreshOfficer(Person p, Officer officer, StealthSim sim, Color state, AnimConfig anim, ViewConfig view, float dt)
        {
            Vec2 at = officer.Pose.Position;
            bool catching = sim.Outcome == Outcome.Caught && officer.Catches(sim.PlayerPosition);
            bool fired = sim.Outcome == Outcome.Shot && officer.Fired;
            float facing = catching || fired ? (sim.PlayerPosition - at).AngleDegrees : officer.Pose.Facing;
            if (officer.State == OfficerState.Down) facing = SideOf(facing);
            float distance = Vec2.Distance(at, p.Last);
            float speed = dt > 0f ? distance / dt : 0f;
            float turnSpeed = dt > 0f ? Math.Abs(Angles.Delta(p.LastFacing, facing)) / dt : 0f;

            if (officer.State != OfficerState.Alert) p.AlertSeconds = 0f;
            else if (p.LastState != OfficerState.Alert) p.AlertSeconds = dt;
            else p.AlertSeconds += dt;
            if (officer.State == OfficerState.Down)
            {
                if (p.LastState != OfficerState.Down) p.View.Dress(knockedOut);
                p.DownSeconds += dt;
                p.View.LoseCap(itemArt.guard_capOff, spriteMaterial, Mathf.Clamp01(p.DownSeconds / anim.downSeconds), facing == FaceLeft);
            }
            p.LastState = officer.State;

            FigureClip clip = ClipPicker.Officer(sim.Outcome, officer.State, catching, officer.Aiming, speed, turnSpeed, p.AlertSeconds, anim);
            p.Animator.Tick(clip, facing, distance, Angles.Delta(p.LastFacing, facing), dt);
            p.Badge.Tick(BadgeOf(officer.State), dt);
            p.Last = at;
            p.LastFacing = facing;

            p.View.Place(at, mapHeight);
            Color ring = officer.Stopped ? StoppedColor(officer.State, view.kit) : state;
            p.View.Apply(p.Animator, p.Badge, facing, WithAlpha(ring, view.ringAlpha), state);
            if (!fired) return;
            if (weapon == Weapon.Taser)
            {
                if (!shock.Fired) shock.Fire(p.View.Muzzle, player.View.Chest);
            }
            else if (!shot.Fired)
            {
                shot.Fire(p.View.Muzzle, player.View.Chest);
            }
        }

        static BadgeKind BadgeOf(OfficerState state)
        {
            switch (state)
            {
                case OfficerState.Suspicious: return BadgeKind.Question;
                case OfficerState.Alert: return BadgeKind.Alert;
                default: return BadgeKind.None;
            }
        }

        CameraMood MoodOf(WallCamera camera)
        {
            if (camera.Alarmed) return CameraMood.Alarmed;
            return camera.Suspicion >= config.stealth.suspicion.suspiciousAt ? CameraMood.Suspicious : CameraMood.Calm;
        }

        static Color StoppedColor(OfficerState state, KitViewConfig look) =>
            state == OfficerState.Held ? look.held : state == OfficerState.Down ? look.down : look.frozen;

        static Color OfficerColor(OfficerState state, ViewConfig view)
        {
            switch (state)
            {
                case OfficerState.Suspicious: return view.suspicious;
                case OfficerState.Alert: return view.alert;
                default: return view.calm;
            }
        }

        static Color WithAlpha(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
    }
}
