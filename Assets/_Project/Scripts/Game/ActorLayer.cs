using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Turns one attempt's sim state into figures, cameras and cones; it reads the sim and never changes it.
    public sealed class ActorLayer : MonoBehaviour
    {
        const float FaceUp = 90f;
        const float FaceDown = -90f;
        const float MovedEpsilon = 1e-4f;

        [SerializeField] HiddenConfig config;
        [SerializeField] FigureArtSet art;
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

        Person player;
        Person[] officers;
        ConeView[] officerCones;
        CameraView[] cameraViews;
        ConeView[] cameraCones;
        float mapHeight;

        // Read-only windows for the tests that check the sim's state reaches the picture.
        public FigureClip PlayerClip => player.Animator.Clip;

        public FigureClip OfficerClip(int index) => officers[index].Animator.Clip;

        public void Bind(StealthSim sim, GeneratedLevel level)
        {
            ViewUtil.DiscardChildren(transform);
            ViewConfig view = config.view;
            mapHeight = level.Map.Height;

            officers = new Person[sim.Officers.Count];
            officerCones = new ConeView[officers.Length];
            cameraViews = new CameraView[sim.Cameras.Count];
            cameraCones = new ConeView[cameraViews.Length];

            int o = 0;
            int c = 0;
            for (int i = 0; i < level.Enemies.Count; i++)
            {
                EnemySpec enemy = level.Enemies[i];
                if (enemy.Kind == EnemyKind.Patrol)
                {
                    officerCones[o] = NewCone("OfficerCone" + o, level.Map, enemy.Cone);
                    Vec2 start = sim.Officers[o].Pose.Position;
                    officers[o] = NewPerson("Officer" + o, art.officer, true, view.ringDiameter, start, sim.Officers[o].Pose.Facing);
                    o++;
                }
                else
                {
                    cameraCones[c] = NewCone("CameraCone" + c, level.Map, enemy.Cone);
                    cameraViews[c] = CameraView.Create(transform, "Camera" + c, art, disc, spriteMaterial, view);
                    c++;
                }
            }

            player = NewPerson("Player", art.prisoner, false, 2f * config.stealth.move.radius, sim.PlayerPosition, FaceUp);
            Refresh(sim, 0f);
        }

        Person NewPerson(string name, CharacterArt character, bool torch, float ringDiameter, Vec2 at, float facing)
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

        ConeView NewCone(string name, GridMap map, ViewCone cone)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<ConeView>();
            view.Setup(map, cone, config.view.raysPerCone, coneMaterial);
            return view;
        }

        // dt is the frame's clamped time; it keeps running after the outcome so the end poses still move behind the panel.
        public void Refresh(StealthSim sim, float dt)
        {
            ViewConfig view = config.view;
            AnimConfig anim = view.anim;

            RefreshPlayer(sim, anim, view, dt);

            for (int i = 0; i < officers.Length; i++)
            {
                Officer officer = sim.Officers[i];
                Color state = OfficerColor(officer.State, view);
                RefreshOfficer(officers[i], officer, sim, state, anim, view, dt);
                officerCones[i].Draw(officer.Pose, WithAlpha(state, view.coneAlpha));
            }

            for (int i = 0; i < cameraViews.Length; i++)
            {
                WallCamera camera = sim.Cameras[i];
                CameraMood mood = MoodOf(camera);
                cameraViews[i].Refresh(camera.Pose.Position, camera.Pose.Facing, mood, dt);
                cameraCones[i].Draw(camera.Pose, WithAlpha(CameraColor(camera, view), view.coneAlpha));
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
            float speed = dt > 0f ? distance / dt : 0f;

            FigureClip clip = ClipPicker.Player(sim.Outcome, sim.Stance, sim.Hidden, speed, anim);
            p.Animator.Tick(clip, facing, distance, 0f, dt);
            p.Badge.Tick(BadgeKind.None, dt);
            p.Last = at;
            p.LastFacing = facing;

            Color ring = Color.Lerp(view.player, view.hideOutline, p.Animator.HideAmount);
            p.View.Place(at, mapHeight);
            p.View.Apply(p.Animator, p.Badge, facing, WithAlpha(ring, anim.playerRingAlpha), Color.white);
        }

        void RefreshOfficer(Person p, Officer officer, StealthSim sim, Color state, AnimConfig anim, ViewConfig view, float dt)
        {
            Vec2 at = officer.Pose.Position;
            bool catching = sim.Outcome == Outcome.Caught && officer.Catches(sim.PlayerPosition);
            float facing = catching ? (sim.PlayerPosition - at).AngleDegrees : officer.Pose.Facing;
            float distance = Vec2.Distance(at, p.Last);
            float speed = dt > 0f ? distance / dt : 0f;
            float turnSpeed = dt > 0f ? Math.Abs(Angles.Delta(p.LastFacing, facing)) / dt : 0f;

            if (officer.State != OfficerState.Alert) p.AlertSeconds = 0f;
            else if (p.LastState != OfficerState.Alert) p.AlertSeconds = dt;
            else p.AlertSeconds += dt;
            p.LastState = officer.State;

            FigureClip clip = ClipPicker.Officer(sim.Outcome, officer.State, catching, speed, turnSpeed, p.AlertSeconds, anim);
            p.Animator.Tick(clip, facing, distance, Angles.Delta(p.LastFacing, facing), dt);
            p.Badge.Tick(BadgeOf(officer.State), dt);
            p.Last = at;
            p.LastFacing = facing;

            p.View.Place(at, mapHeight);
            p.View.Apply(p.Animator, p.Badge, facing, WithAlpha(state, view.ringAlpha), state);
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

        Color CameraColor(WallCamera camera, ViewConfig view)
        {
            if (camera.Alarmed) return view.alert;
            return camera.Suspicion >= config.stealth.suspicion.suspiciousAt ? view.suspicious : view.cameraCone;
        }

        static Color WithAlpha(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
    }
}
