using Hidden.Core;

namespace Hidden.Game
{
    // Chooses the clip a figure plays from what the sim says it is doing; the first matching rule wins.
    public static class ClipPicker
    {
        public static FigureClip Player(Outcome outcome, Weapon weapon, Stance stance, bool hidden, float speed, AnimConfig c)
        {
            if (outcome == Outcome.Won) return FigureClip.Escaped;
            if (outcome == Outcome.Caught) return FigureClip.Caught;
            if (outcome == Outcome.Shot) return weapon == Weapon.Taser ? FigureClip.Shocked : FigureClip.Down;
            if (hidden) return FigureClip.Hide;
            // A push into a wall keeps the stance but covers no ground, and feet must not run on the spot.
            if (speed < c.movingSpeed) return FigureClip.Idle;
            switch (stance)
            {
                case Stance.Sneak: return FigureClip.Sneak;
                case Stance.Walk: return FigureClip.Walk;
                case Stance.Run: return FigureClip.Run;
                default: return FigureClip.Idle;
            }
        }

        public static FigureClip Officer(Outcome outcome, OfficerState state, bool catching, bool aiming, float speed,
            float turnSpeed, float alertSeconds, AnimConfig c)
        {
            if (state == OfficerState.Down) return FigureClip.Fallen;
            if (state == OfficerState.Held) return FigureClip.HandsUp;
            if (state == OfficerState.Frozen) return FigureClip.Shocked;
            if (catching) return FigureClip.Catch;
            // The raised gun is the player's warning, so it shows at once instead of the startle.
            if (aiming && (outcome == Outcome.Playing || outcome == Outcome.Shot)) return FigureClip.Aim;
            if (outcome != Outcome.Playing) return FigureClip.Idle;
            // The sim has no startle pause, so the first moments of an alert are drawn as one.
            if (state == OfficerState.Alert && alertSeconds < c.startleSeconds) return FigureClip.Startle;
            if (speed >= c.movingSpeed) return state == OfficerState.Alert ? FigureClip.Run : FigureClip.Walk;
            if (state == OfficerState.Suspicious) return FigureClip.Look;
            if (turnSpeed > c.turningDegreesPerSecond) return FigureClip.Turn;
            return state == OfficerState.Alert ? FigureClip.Look : FigureClip.Idle;
        }
    }
}
