namespace Hidden.Core
{
    // An enemy's undisturbed motion as a pure function of time, so the game and the solver agree on where it is.
    public interface ICalmMotion
    {
        Pose PoseAt(float time);
    }
}
