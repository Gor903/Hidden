namespace Hidden.Core
{
    // Facing is degrees counter-clockwise from +x.
    public readonly struct Pose
    {
        public readonly Vec2 Position;
        public readonly float Facing;

        public Pose(Vec2 position, float facing)
        {
            Position = position;
            Facing = facing;
        }
    }
}
