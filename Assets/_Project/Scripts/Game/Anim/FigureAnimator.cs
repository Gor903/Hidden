using System;

namespace Hidden.Game
{
    // Turns what the sim reports each frame into a pose: clip choice is made outside, this keeps the clock, the blend and the facing.
    public sealed class FigureAnimator
    {
        readonly AnimConfig config;
        readonly bool torch;
        FigurePose blendFrom;
        float blendSeconds;
        bool blending;
        float clipSeconds;

        public FigureAnimator(AnimConfig config, bool torch)
        {
            this.config = config;
            this.torch = torch;
            Reset(Facing4.Front);
        }

        public FigurePose Pose { get; private set; }
        public Facing4 Facing { get; private set; }
        public FigureClip Clip { get; private set; }
        public float Phase { get; private set; }
        public float HideAmount { get; private set; }

        public void Reset(Facing4 facing)
        {
            Facing = facing;
            Clip = FigureClip.Idle;
            Phase = 0f;
            HideAmount = 0f;
            clipSeconds = 0f;
            blending = false;
            Pose = Target(0f);
        }

        public void Tick(FigureClip clip, float facingDegrees, float distanceCells, float turnedDegrees, float dt)
        {
            if (dt <= 0f) return;

            Facing = FacingPicker.Pick(Facing, facingDegrees, config.facingHysteresis);

            if (clip != Clip) Begin(clip);
            else clipSeconds += dt;

            Phase = Wrap(Phase + PhaseStep(clip, distanceCells, turnedDegrees));

            FigurePose target = Target(facingDegrees);
            if (blending)
            {
                blendSeconds += dt;
                float t = Math.Min(1f, blendSeconds / config.poseBlendSeconds);
                Pose = FigurePose.Lerp(blendFrom, target, t * t * (3f - 2f * t));
                if (t >= 1f) blending = false;
            }
            else Pose = target;

            float fade = dt / config.hideFadeSeconds;
            HideAmount = clip == FigureClip.Hide ? Math.Min(1f, HideAmount + fade) : Math.Max(0f, HideAmount - fade);
        }

        void Begin(FigureClip clip)
        {
            if (!IsCycle(clip) || !IsCycle(Clip)) Phase = 0f;
            blendFrom = Pose;
            blendSeconds = 0f;
            blending = true;
            clipSeconds = 0f;
            Clip = clip;
        }

        FigurePose Target(float facingDegrees)
        {
            FigurePose pose = ClipLibrary.Evaluate(Clip, Phase, clipSeconds, !torch, config);
            if (torch && HoldsTorch(Clip))
                pose = pose.With(nearArm: config.torchArmDegrees + config.torchFollow * FacingPicker.Raise(Facing, facingDegrees));
            // The gun points along the exact facing, which the four drawn views only approximate.
            if (Clip == FigureClip.Aim) pose = pose.With(farArm: pose.FarArm + FacingPicker.Raise(Facing, facingDegrees));
            return pose;
        }

        float PhaseStep(FigureClip clip, float distanceCells, float turnedDegrees)
        {
            if (clip == FigureClip.Turn) return Math.Abs(turnedDegrees) / config.turnDegreesPerCycle;
            GaitClip gait = ClipLibrary.Gait(clip == FigureClip.Startle ? FigureClip.Run : clip);
            if (gait == null) return 0f;
            return distanceCells / (gait.StrideUnits * config.figureHeight / FigureRig.StandingHeight);
        }

        static bool IsCycle(FigureClip clip) => clip == FigureClip.Walk || clip == FigureClip.Run || clip == FigureClip.Sneak
            || clip == FigureClip.Turn || clip == FigureClip.Startle;

        static bool HoldsTorch(FigureClip clip) => clip == FigureClip.Idle || clip == FigureClip.Turn || clip == FigureClip.Walk
            || clip == FigureClip.Look || clip == FigureClip.Aim;

        static float Wrap(float phase) => phase - (float)Math.Floor(phase);
    }
}
