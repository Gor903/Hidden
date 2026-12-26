using System;

namespace Hidden.Core
{
    // Poses written down at equal times, so an enemy who left his schedule can be searched like one who keeps it.
    internal sealed class RecordedMotion : ICalmMotion
    {
        readonly Pose[] poses;
        readonly float interval;

        public RecordedMotion(Pose[] poses, float interval)
        {
            this.poses = poses;
            this.interval = interval;
        }

        public Pose PoseAt(float time) => poses[Math.Min(poses.Length - 1, (int)Math.Round(time / interval))];
    }
}
