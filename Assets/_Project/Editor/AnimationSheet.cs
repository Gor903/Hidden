using System;
using Hidden.Core;
using Hidden.Game;
using UnityEngine;

namespace Hidden.Editor
{
    // Lays out a contact sheet of one character, the prisoner in a chosen look: a row per clip, and four moments of it for each of the four views.
    public static class AnimationSheet
    {
        public enum Who { Prisoner, Officer, Camera }

        public const float PixelsPerCell = 120f;
        public const int Moments = 4;

        const float CellWidth = 1.2f;
        const float CellHeight = 1.8f;
        const float FootRise = 0.3f;
        const float Step = 0.01f;
        const float SettleSeconds = 0.3f;
        const float LineThickness = 0.02f;
        const float CameraRise = 0.55f;
        const float CameraBlinkStart = 0.3f;
        const float HalfCycle = 0.5f;
        const float ShakeQuarters = 4f;
        const int OrderBackground = -100;
        const int OrderLines = -99;

        // Left, right, front, back: the order of the concept strip.
        static readonly float[] ViewDegrees = { 180f, 0f, -90f, 90f };

        static readonly FigureClip[] PrisonerRows =
            { FigureClip.Walk, FigureClip.Run, FigureClip.Sneak, FigureClip.Idle, FigureClip.Hide, FigureClip.Caught, FigureClip.Down, FigureClip.Escaped, FigureClip.Shocked };

        static readonly FigureClip[] OfficerRows =
            { FigureClip.Walk, FigureClip.Run, FigureClip.Idle, FigureClip.Turn, FigureClip.Look, FigureClip.Startle, FigureClip.Aim, FigureClip.Catch, FigureClip.HandsUp, FigureClip.Fallen };

        static readonly CameraMood[] CameraRows = { CameraMood.Calm, CameraMood.Suspicious, CameraMood.Alarmed, CameraMood.Off };

        public static int Columns => ViewDegrees.Length * Moments;

        public static int RowCount(Who who) => who == Who.Camera ? CameraRows.Length : who == Who.Prisoner ? PrisonerRows.Length : OfficerRows.Length;

        public static int WidthPixels => Mathf.RoundToInt(Columns * CellWidth * PixelsPerCell);

        public static int HeightPixels(Who who) => Mathf.RoundToInt(RowCount(who) * CellHeight * PixelsPerCell);

        // Builds the sheet under a new root and points the camera at it; the caller renders it and then destroys the root.
        public static GameObject Build(Who who, FigureArtSet art, ViewConfig view, Sprite disc, Sprite square, Material material, Camera camera, Look look)
        {
            DressedArt dressed = who == Who.Prisoner ? art.prisoner.Dress(look) : DressedArt.Plain(art.officer);
            int rows = RowCount(who);
            float width = Columns * CellWidth;
            float height = rows * CellHeight;
            var root = new GameObject("AnimationSheet");
            root.transform.position = new Vector3(0f, 0f, 0f);

            Rect(root.transform, square, material, view.floor, new Vector2(width * 0.5f, height * 0.5f), new Vector2(width, height), OrderBackground);
            for (int c = ViewDegrees.Length; c < Columns; c += Moments)
                Rect(root.transform, square, material, view.shadow, new Vector2(c * CellWidth, height * 0.5f), new Vector2(LineThickness, height), OrderLines);
            for (int r = 1; r < rows; r++)
                Rect(root.transform, square, material, view.shadow, new Vector2(width * 0.5f, r * CellHeight), new Vector2(width, LineThickness), OrderLines);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    float x = (c + HalfCycle) * CellWidth;
                    float y = height - (r + 1) * CellHeight + FootRise;
                    int viewIndex = c / Moments;
                    int moment = c % Moments;
                    if (who == Who.Camera) PlaceCamera(root.transform, art, view, disc, material, CameraRows[r], ViewDegrees[viewIndex], moment, new Vector2(x, y + CameraRise));
                    else PlaceFigure(root.transform, who, art, dressed, view, disc, material, r, ViewDegrees[viewIndex], moment, new Vector2(x, y), height);
                }
            }

            camera.orthographic = true;
            camera.orthographicSize = height * 0.5f;
            camera.transform.position = new Vector3(width * 0.5f, height * 0.5f, camera.transform.position.z);
            return root;
        }

        static void PlaceFigure(Transform parent, Who who, FigureArtSet art, DressedArt dressed, ViewConfig view, Sprite disc, Material material,
            int row, float facing, int moment, Vector2 at, float mapHeight)
        {
            bool torch = who == Who.Officer;
            FigureClip clip = (torch ? OfficerRows : PrisonerRows)[row];
            AnimConfig anim = view.anim;
            FigureAnimator animator = Sample(anim, torch, clip, facing, moment);

            float ring = torch ? view.ringDiameter : 2f * new StealthConfig().move.radius;
            FigureView figure = FigureView.Create(parent, who + "_" + clip + "_" + moment, art, dressed, torch, disc, material, view, ring);
            figure.Place(new Vec2(at.x, at.y), mapHeight);

            var badge = new BadgeState(anim);
            if (clip == FigureClip.Startle) badge.Tick(BadgeKind.Alert, SettleSeconds);
            else if (clip == FigureClip.Look) badge.Tick(BadgeKind.Question, SettleSeconds);
            Color ringColor = torch ? new Color(view.calm.r, view.calm.g, view.calm.b, view.ringAlpha)
                : Color.Lerp(view.player, view.hideOutline, animator.HideAmount);
            if (!torch) ringColor.a = anim.playerRingAlpha;
            figure.Apply(animator, badge, facing, ringColor, view.calm);
        }

        // Settles an animator into one moment of a clip: gaits at a phase, the rest at a time since they began.
        static FigureAnimator Sample(AnimConfig anim, bool torch, FigureClip clip, float facing, int moment)
        {
            var animator = new FigureAnimator(anim, torch);
            animator.Reset(FacingPicker.Nearest(facing));

            GaitClip gait = ClipLibrary.Gait(clip == FigureClip.Startle ? FigureClip.Run : clip);
            float phase = 0f;
            float seconds = SettleSeconds;
            if (gait != null && clip != FigureClip.Startle)
            {
                float[] phases = { 0f, gait.PassAt, HalfCycle, HalfCycle + gait.PassAt };
                phase = phases[moment];
            }
            else seconds = TimedMoments(clip, anim)[moment];

            float cells = gait == null ? 0f : phase * gait.StrideUnits * anim.figureHeight / FigureRig.StandingHeight;
            float turned = clip == FigureClip.Turn ? phase * anim.turnDegreesPerCycle : 0f;
            animator.Tick(clip, facing, clip == FigureClip.Turn ? 0f : cells, turned, Step);
            if (clip == FigureClip.Startle) animator.Tick(clip, facing, MomentCells(anim, moment), 0f, Step);
            for (float t = Step; t < seconds; t += Step) animator.Tick(clip, facing, 0f, 0f, Step);
            return animator;
        }

        // A startle runs its legs while it jolts, so each moment gets a different step of the run.
        static float MomentCells(AnimConfig anim, int moment) =>
            ClipLibrary.Gait(FigureClip.Run).StrideUnits * anim.figureHeight / FigureRig.StandingHeight * moment / Moments;

        static float[] TimedMoments(FigureClip clip, AnimConfig anim)
        {
            switch (clip)
            {
                case FigureClip.Idle:
                case FigureClip.Hide:
                case FigureClip.Look:
                    float look = anim.lookSeconds * HalfCycle;
                    return new[] { SettleSeconds, look + anim.lookHoldSeconds * HalfCycle, look + anim.lookHoldSeconds * 1.5f, anim.lookSeconds * 0.75f };
                case FigureClip.Escaped:
                    return new[] { SettleSeconds, anim.cheerSeconds * HalfCycle, anim.cheerSeconds * 0.8f, anim.cheerSeconds };
                case FigureClip.Shocked:
                    float quarter = 1f / (ShakeQuarters * anim.shakeHertz);
                    return new[] { SettleSeconds, SettleSeconds + quarter, SettleSeconds + 2f * quarter, SettleSeconds + 3f * quarter };
                case FigureClip.Down:
                case FigureClip.Fallen:
                    return new[] { anim.downSeconds * 0.4f, anim.downSeconds * 0.7f, anim.downSeconds, SettleSeconds + anim.downSeconds };
                case FigureClip.Startle:
                    return new[] { SettleSeconds, SettleSeconds + 0.05f, SettleSeconds + 0.1f, SettleSeconds + 0.2f };
                default:
                    return new[] { SettleSeconds, SettleSeconds + 0.2f, SettleSeconds + 0.4f, SettleSeconds + 0.6f };
            }
        }

        static void PlaceCamera(Transform parent, FigureArtSet art, ViewConfig view, Sprite disc, Material material, CameraMood mood,
            float facing, int moment, Vector2 at)
        {
            CameraView camera = CameraView.Create(parent, "Camera_" + mood + "_" + moment, art, disc, material, view);
            AnimConfig anim = view.anim;
            float period = mood == CameraMood.Alarmed ? anim.ledAlarmSeconds : mood == CameraMood.Suspicious ? anim.ledSuspiciousSeconds : anim.ledCalmSeconds;
            float until = CameraBlinkStart + moment * period * HalfCycle;
            for (float t = 0f; t < until; t += Step) camera.Refresh(new Vec2(at.x, at.y), facing, mood, Step);
        }

        static void Rect(Transform parent, Sprite square, Material material, Color color, Vector2 center, Vector2 size, int order)
        {
            var go = new GameObject("Backdrop");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = order;
        }
    }
}
