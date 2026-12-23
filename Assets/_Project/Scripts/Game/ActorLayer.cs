using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Turns one attempt's sim state into sprites and cones; it reads the sim and never changes it.
    public sealed class ActorLayer : MonoBehaviour
    {
        const float FaceUp = 90f;
        const float MovedEpsilon = 1e-4f;

        [SerializeField] HiddenConfig config;
        [SerializeField] Sprite disc;
        [SerializeField] Sprite square;
        [SerializeField] Material spriteMaterial;
        [SerializeField] Material coneMaterial;

        ActorView player;
        ActorView[] officerViews;
        ConeView[] officerCones;
        ActorView[] cameraViews;
        ConeView[] cameraCones;
        Vec2 lastPlayer;
        float playerFacing;

        public void Bind(StealthSim sim, GeneratedLevel level)
        {
            ViewUtil.DiscardChildren(transform);
            ViewConfig view = config.view;

            int officers = sim.Officers.Count;
            int cameras = sim.Cameras.Count;
            officerViews = new ActorView[officers];
            officerCones = new ConeView[officers];
            cameraViews = new ActorView[cameras];
            cameraCones = new ConeView[cameras];

            int o = 0;
            int c = 0;
            for (int i = 0; i < level.Enemies.Count; i++)
            {
                EnemySpec enemy = level.Enemies[i];
                if (enemy.Kind == EnemyKind.Patrol)
                {
                    officerCones[o] = NewCone("OfficerCone" + o, level.Map, enemy.Cone);
                    officerViews[o] = ActorView.Create(transform, "Officer" + o, disc, disc, spriteMaterial, view.officer,
                        view.officerNose, view.officerDiameter, view, view.ringDiameter, SortOrder.Body);
                    o++;
                }
                else
                {
                    cameraCones[c] = NewCone("CameraCone" + c, level.Map, enemy.Cone);
                    cameraViews[c] = ActorView.Create(transform, "Camera" + c, square, disc, spriteMaterial, view.cameraBody,
                        view.cameraLed, view.cameraSize, view, 0f, SortOrder.Body);
                    c++;
                }
            }

            player = ActorView.Create(transform, "Player", disc, disc, spriteMaterial, view.player, view.playerNose,
                view.playerDiameter, view, 0f, SortOrder.Player);
            lastPlayer = sim.PlayerPosition;
            playerFacing = FaceUp;
            Refresh(sim);
        }

        ConeView NewCone(string name, GridMap map, ViewCone cone)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<ConeView>();
            view.Setup(map, cone, config.view.raysPerCone, coneMaterial);
            return view;
        }

        public void Refresh(StealthSim sim)
        {
            ViewConfig view = config.view;

            Vec2 at = sim.PlayerPosition;
            Vec2 moved = at - lastPlayer;
            if (moved.Length > MovedEpsilon) playerFacing = moved.AngleDegrees;
            lastPlayer = at;
            player.Place(at, playerFacing);
            player.SetDimmed(sim.Hidden);

            for (int i = 0; i < officerViews.Length; i++)
            {
                Officer officer = sim.Officers[i];
                Color state = OfficerColor(officer.State, view);
                officerViews[i].Place(officer.Pose.Position, officer.Pose.Facing);
                officerViews[i].SetRing(WithAlpha(state, view.ringAlpha));
                officerCones[i].Draw(officer.Pose, WithAlpha(state, view.coneAlpha));
            }

            for (int i = 0; i < cameraViews.Length; i++)
            {
                WallCamera camera = sim.Cameras[i];
                Color state = CameraColor(camera, view);
                cameraViews[i].Place(camera.Pose.Position, camera.Pose.Facing);
                cameraCones[i].Draw(camera.Pose, WithAlpha(state, view.coneAlpha));
            }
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
