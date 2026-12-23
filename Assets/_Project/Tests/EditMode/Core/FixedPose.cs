using Hidden.Core;

namespace Hidden.Tests.Core
{
    sealed class FixedPose : ICalmMotion
    {
        readonly Pose pose;

        public FixedPose(float x, float y, float facing)
        {
            pose = new Pose(new Vec2(x, y), facing);
        }

        public Pose PoseAt(float time) => pose;
    }
}
