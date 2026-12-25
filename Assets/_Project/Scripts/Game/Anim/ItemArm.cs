using System;

namespace Hidden.Game
{
    public enum ItemGesture { None, Aim, Throw, Point, Press, Lower, Reach }

    // The arm that uses an item, laid over whatever the legs are doing; it is only a picture and holds nobody up.
    public sealed class ItemArm
    {
        const float Level = 90f;

        readonly AnimConfig config;
        float seconds;
        float loweredFrom;

        public ItemArm(AnimConfig config) => this.config = config;

        public ItemGesture Gesture { get; private set; }
        // How much of the arm is the gesture's and not the walk's.
        public float Weight { get; private set; }
        // The thrown thing has left the hand, and a lowered arm has put it away.
        public bool Holds => Gesture == ItemGesture.Aim || Gesture == ItemGesture.Point || Gesture == ItemGesture.Press;
        // He faces what he does it to; a jammer has no direction.
        public bool Turns => Gesture == ItemGesture.Aim || Gesture == ItemGesture.Throw || Gesture == ItemGesture.Point || Gesture == ItemGesture.Reach;

        // Aiming goes on for as long as it is asked for; anything else starts anew.
        public void Start(ItemGesture gesture)
        {
            if (gesture == ItemGesture.Aim && Gesture == ItemGesture.Aim) return;
            loweredFrom = Weight;
            Gesture = gesture;
            seconds = 0f;
            Weight = WeightNow();
        }

        // Only an aim can be called off; the rest is over in a moment by itself.
        public void StopAiming()
        {
            if (Gesture == ItemGesture.Aim) Start(ItemGesture.Lower);
        }

        public void Tick(float dt)
        {
            if (Gesture == ItemGesture.None) return;
            seconds += dt;
            Weight = WeightNow();
            if (Weight <= 0f && Gesture != ItemGesture.Aim && Gesture != ItemGesture.Press && Gesture != ItemGesture.Reach) Gesture = ItemGesture.None;
            else if ((Gesture == ItemGesture.Press || Gesture == ItemGesture.Reach) && seconds >= config.armHoldSeconds + config.armOutSeconds) Gesture = ItemGesture.None;
        }

        // Pointing is there at once, because the shot leaves on the same frame.
        float WeightNow()
        {
            switch (Gesture)
            {
                case ItemGesture.Aim: return Math.Min(1f, seconds / config.armInSeconds);
                case ItemGesture.Throw: return Out(seconds - config.throwSeconds);
                case ItemGesture.Point: return Out(seconds - config.armHoldSeconds);
                case ItemGesture.Press:
                case ItemGesture.Reach: return Math.Min(Math.Min(1f, seconds / config.armInSeconds), Out(seconds - config.armHoldSeconds));
                case ItemGesture.Lower: return loweredFrom * Out(seconds);
                default: return 0f;
            }
        }

        float Out(float since) => 1f - Math.Min(1f, Math.Max(0f, since) / config.armOutSeconds);

        public FigurePose Over(in FigurePose body, Facing4 facing, float facingDegrees)
        {
            if (Weight <= 0f) return body;
            return body.With(nearArm: body.NearArm + (Degrees(facing, facingDegrees) - body.NearArm) * Weight);
        }

        float Degrees(Facing4 facing, float facingDegrees)
        {
            switch (Gesture)
            {
                case ItemGesture.Throw:
                    float u = Math.Min(1f, seconds / config.throwSeconds);
                    return config.armBackDegrees + (config.armThrownDegrees - config.armBackDegrees) * u;
                case ItemGesture.Point:
                case ItemGesture.Reach: return PointDegrees(facing, facingDegrees);
                case ItemGesture.Press: return config.armPressDegrees;
                default: return config.armBackDegrees;
            }
        }

        // Straight at the viewer or away an arm is only a stub, so there it points down or up the map instead.
        float PointDegrees(Facing4 facing, float facingDegrees)
        {
            if (facing == Facing4.Front) return config.armTowardDegrees;
            return facing == Facing4.Back ? config.armAwayDegrees : Level + FacingPicker.Raise(facing, facingDegrees);
        }
    }
}
