namespace Hidden.Core
{
    public readonly struct ViewCone
    {
        public readonly float HalfAngle;
        public readonly float Range;

        public ViewCone(float halfAngle, float range)
        {
            HalfAngle = halfAngle;
            Range = range;
        }
    }
}
