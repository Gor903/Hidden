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
        // Made by the first shock on that guard, since most runs have none.
        ShockView[] officerShocks;
        ShotView shot;
        ShockView shock;
        Weapon weapon;
        DressedArt dressed;
        float shotSeconds;
        float mapHeight;

        // Read-only windows for the tests that check the sim's state reaches the picture.
        public FigureClip PlayerClip => player.Animator.Clip;

        public ThrowView Thrown { get; private set; }

        public bool PieShown(int index) => pies[index].Shown;

        public FigureClip OfficerClip(int index) => officers[index].Animator.Clip;

        // Stays on through lost lives and new levels, and shows on the player already standing there.
        public void Wear(Look look)
        {
            dressed = art.prisoner.Dress(look);
            player?.View.Dress(dressed);
        }

        public void Bind(StealthSim sim, GeneratedLevel level, Weapon weapon)
        {
            ViewUtil.DiscardChildren(transform);
            ViewConfig view = config.view;
            mapHeight = level.Map.Height;
            this.weapon = weapon;
            shotSeconds = 0f;

            officers = new Person[sim.Officers.Count];
            officerSights = new SightView[officers.Length];
            pies = new PieView[officers.Length];
            officerShocks = new ShockView[officers.Length];
            cameraViews = new CameraView[sim.Cameras.Count];
            cameraSights = new SightView[cameraViews.Length];

            DressedArt uniform = DressedArt.Plain(art.officer);
            int o = 0;
            int c = 0;
            for (int i = 0; i < level.Enemies.Count; i++)
            {
                EnemySpec enemy = level.Enemies[i];
                if (enemy.Kind == EnemyKind.Patrol)
                {
                    officerSights[o] = NewSight("Officer", o, level.Map, enemy.View);
                    Vec2 start = sim.Officers[o].Pose.Position;
                    officers[o] = NewPerson("Officer" + o, uniform, true, view.ringDiameter, start, sim.Officers[o].Pose.Facing);
                    officers[o].View.Carry(weapon);
                    pies[o] = PieView.Create(transform, "Pie" + o, disc, spriteMaterial, coneMaterial, view);
                    o++;
                }
                else
                {
                    cameraSights[c] = NewSight("Camera", c, level.Map, enemy.View);
                    cameraViews[c] = CameraView.Create(transform, "Camera" + c, art, disc, spriteMaterial, view);
                    c++;
                }
            }

            shot = new ShotView(transform, disc, spriteMaterial, view);
            Thrown = new ThrowView(transform, disc, itemArt, spriteMaterial, view);
            shock = new ShockView(transform, art.lens, spriteMaterial, view);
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
        SightView NewSight(string who, int index, GridMap map, ViewField field)
        {
            var sight = new SightView { Focus = NewCone(who + "Cone" + index, map, field.Focus, SortOrder.Cone, 0f) };
            if (!field.HasPeripheral) return sight;
            float halfWing = (field.Peripheral.HalfAngle - field.Focus.HalfAngle) / 2f;
            float turn = field.Focus.HalfAngle + halfWing;
            var wing = new ViewCone(halfWing, field.Peripheral.Range);
            sight.LeftWing = NewCone(who + "LeftWing" + index, map, wing, SortOrder.Periphery, turn);
            sight.RightWing = NewCone(who + "RightWing" + index, map, wing, SortOrder.Periphery, -turn);
            return sight;
        }

        ConeView NewCone(string name, GridMap map, ViewCone cone, int order, float turn)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<ConeView>();
            view.Setup(map, cone, config.view.raysPerCone, coneMaterial, order, turn);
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

        // The player's electroshock, from his chest to the guard's.
        public void ShockOfficer(int index)
        {
            if (officerShocks[index] == null) officerShocks[index] = new ShockView(transform, art.lens, spriteMaterial, config.view);
            officerShocks[index].Fire(player.View.Chest, officers[index].View.Chest);
        }

        // dt is the frame's clamped time; it keeps running after the outcome so the end poses still move behind the panel.
        public void Refresh(StealthSim sim, float dt)
        {
            ViewConfig view = config.view;
            AnimConfig anim = view.anim;

            shot.Tick(dt);
            shock.Tick(dt);
            Thrown.Refresh(sim.Flights, dt);
            RefreshPlayer(sim, anim, view, dt);

            for (int i = 0; i < officers.Length; i++)
            {
                Officer officer = sim.Officers[i];
                Color state = OfficerColor(officer.State, view);
                RefreshOfficer(officers[i], officer, sim, state, anim, view, dt);
                if (officer.Stopped) HideSight(officerSights[i]);
                else DrawSight(officerSights[i], officer.Pose, officer.State == OfficerState.Alert, view);
                pies[i].Show(officer.Pose.Position, officer.StopLeft);
                if (officerShocks[i] == null) continue;
                if (officer.Stopped) officerShocks[i].Tick(dt);
                else officerShocks[i].Stop();
            }

            for (int i = 0; i < cameraViews.Length; i++)
            {
                WallCamera camera = sim.Cameras[i];
                CameraMood mood = MoodOf(camera);
                cameraViews[i].Refresh(camera.Pose.Position, camera.Pose.Facing, mood, dt);
                DrawSight(cameraSights[i], camera.Pose, camera.Alarmed, view);
            }
        }

        void RefreshPlayer(StealthSim sim, AnimConfig anim, ViewConfig view, float dt)
        {
            Person p = player;
            Vec2 at = sim.PlayerPosition;
            float distance = Vec2.Distance(at, p.Last);
            float facing = p.LastFacing;
            if (distance > MovedEpsilon) facing = (at - p.Last).AngleDegrees;
            // Once the attempt ends the figure turns to the viewer, whom the panel is about to address.
            if (sim.Outcome != Outcome.Playing) facing = FaceDown;
            // A fall only reads from the side, so it goes to whichever side the player was heading; a shock keeps him on his feet.
            if (sim.Outcome == Outcome.Shot && weapon == Weapon.Gun) facing = Math.Abs(p.LastFacing) <= FaceUp ? FaceRight : FaceLeft;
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
            float distance = Vec2.Distance(at, p.Last);
            float speed = dt > 0f ? distance / dt : 0f;
            float turnSpeed = dt > 0f ? Math.Abs(Angles.Delta(p.LastFacing, facing)) / dt : 0f;

            if (officer.State != OfficerState.Alert) p.AlertSeconds = 0f;
            else if (p.LastState != OfficerState.Alert) p.AlertSeconds = dt;
            else p.AlertSeconds += dt;
            p.LastState = officer.State;

            FigureClip clip = ClipPicker.Officer(sim.Outcome, officer.State, catching, officer.Aiming, speed, turnSpeed, p.AlertSeconds, anim);
            p.Animator.Tick(clip, facing, distance, Angles.Delta(p.LastFacing, facing), dt);
            p.Badge.Tick(BadgeOf(officer.State), dt);
            p.Last = at;
            p.LastFacing = facing;

            p.View.Place(at, mapHeight);
            Color ring = officer.Stopped ? view.kit.frozen : state;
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
