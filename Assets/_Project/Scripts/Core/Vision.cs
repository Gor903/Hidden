using System;

namespace Hidden.Core
{
    // One definition of "can see" shared by the game, the solver and the drawn cone, so the picture cannot disagree with the rule.
    public static class Vision
    {
        public static bool Sees(GridMap map, Pose pose, ViewCone cone, Vec2 target, float rangeMultiplier, Smoke smoke = null)
        {
            if (rangeMultiplier <= 0f) return false;
            Vec2 d = target - pose.Position;
            float dist = d.Length;
            if (dist > cone.Range * rangeMultiplier) return false;
            if (smoke != null && smoke.Hides(pose.Position, target)) return false;
            if (dist <= 0f) return true;
            if (Math.Abs(Angles.Delta(pose.Facing, d.AngleDegrees)) > cone.HalfAngle) return false;
            return GridRay.HasLine(map, pose.Position, target);
        }

        // How strongly the target is seen: 1 in focus, the field's own fraction in the periphery, 0 when unseen.
        public static float Exposure(GridMap map, Pose pose, in ViewField view, Vec2 target, float rangeMultiplier, Smoke smoke = null)
        {
            if (Sees(map, pose, view.Focus, target, rangeMultiplier, smoke)) return 1f;
            return view.HasPeripheral && Sees(map, pose, view.Peripheral, target, rangeMultiplier, smoke) ? view.PeripheralFill : 0f;
        }

        // buffer[0] is the apex; the rest are ray ends from the right edge of the cone to the left, each stopped by walls and smoke.
        public static void Outline(GridMap map, Pose pose, ViewCone cone, Vec2[] buffer, Smoke smoke = null)
        {
            if (buffer.Length == 0) return;
            buffer[0] = pose.Position;
            int rays = buffer.Length - 1;
            for (int i = 0; i < rays; i++)
            {
                float t = rays == 1 ? 0.5f : (float)i / (rays - 1);
                float angle = pose.Facing - cone.HalfAngle + 2f * cone.HalfAngle * t;
                Vec2 dir = Vec2.FromDegrees(angle);
                float reach = GridRay.Cast(map, pose.Position, dir, cone.Range);
                if (smoke != null) reach = smoke.Cast(pose.Position, dir, reach);
                buffer[i + 1] = pose.Position + dir * reach;
            }
        }
    }
}
