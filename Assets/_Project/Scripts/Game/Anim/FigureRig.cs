using System;

namespace Hidden.Game
{
    public enum FigurePart { FarLeg, FarShoe, FarArm, NearLeg, NearShoe, Torso, NearArm, Lens, Head }

    public enum HeadKind { Side, Front, Back }

    // Where one part goes: art units from the feet, y up, rotation in degrees counter-clockwise.
    public struct PartPlacement
    {
        public float X;
        public float Y;
        public float Rotation;
        public float ScaleX;
        public float ScaleY;
    }

    // Poses a cutout figure: the art is drawn facing left, Right mirrors it, Front and Back foreshorten the limbs instead of turning them.
    public static class FigureRig
    {
        public const float StandingHeight = 78f;
        public const float LegLength = 30f;
        public const float FootLength = 28f;
        public const float SoleHeight = 1f;
        public const float TorchLength = 28f;
        public const int PartCount = 9;

        const float SideNearLegX = -2f;
        const float SideFarLegX = 2f;
        const float SideNearShoulderX = -3f;
        const float SideFarShoulderX = 2f;
        const float SideShoulderY = 22f;
        const float SideHeadX = -2f;
        const float SideHeadY = 28f;
        const float DepthLegX = 4f;
        const float DepthArmX = 13.5f;
        const float DepthShoulderY = 23f;
        const float DepthHeadY = 28f;
        const float DegreesToRadians = (float)(Math.PI / 180.0);

        static readonly FigurePart[] SideOrder =
        {
            FigurePart.FarLeg, FigurePart.FarShoe, FigurePart.FarArm, FigurePart.Torso, FigurePart.Head,
            FigurePart.NearArm, FigurePart.Lens, FigurePart.NearLeg, FigurePart.NearShoe,
        };

        static readonly FigurePart[] FrontOrder =
        {
            FigurePart.FarLeg, FigurePart.FarShoe, FigurePart.NearLeg, FigurePart.NearShoe, FigurePart.Torso,
            FigurePart.FarArm, FigurePart.NearArm, FigurePart.Lens, FigurePart.Head,
        };

        static readonly FigurePart[] BackOrder =
        {
            FigurePart.FarLeg, FigurePart.FarShoe, FigurePart.NearLeg, FigurePart.NearShoe, FigurePart.FarArm,
            FigurePart.NearArm, FigurePart.Lens, FigurePart.Torso, FigurePart.Head,
        };

        public static FigurePart[] DrawOrder(Facing4 f)
        {
            switch (f)
            {
                case Facing4.Front: return FrontOrder;
                case Facing4.Back: return BackOrder;
                default: return SideOrder;
            }
        }

        // A head turn swaps the sprite for the other view, since a cutout head cannot rotate in depth.
        public static HeadKind HeadSprite(Facing4 f, int headTurn, out bool mirrored)
        {
            mirrored = false;
            bool side = f == Facing4.Left || f == Facing4.Right;
            if (side) return headTurn != 0 ? HeadKind.Front : HeadKind.Side;
            if (headTurn == 0) return f == Facing4.Front ? HeadKind.Front : HeadKind.Back;
            mirrored = headTurn > 0;
            return HeadKind.Side;
        }

        public static void Solve(in FigurePose p, Facing4 f, AnimConfig c, PartPlacement[] into)
        {
            float s = p.LegScale;
            float hip = SoleHeight + LegLength * s * Math.Max(Cos(p.NearLeg), Cos(p.FarLeg)) + p.Lift;

            if (f == Facing4.Front) SolveDepth(p, 1f, hip, c, into);
            else if (f == Facing4.Back) SolveDepth(p, -1f, hip, c, into);
            else SolveSide(p, hip, into);

            if (p.Roll != 0f) Roll(into, p.Roll);
            bool mirror = f == Facing4.Right;
            if (mirror) Mirror(into);
            if (f == Facing4.Front || f == Facing4.Back)
            {
                HeadSprite(f, p.HeadTurn, out bool mirrored);
                if (mirrored) into[(int)FigurePart.Head].ScaleX = -1f;
            }
        }

        // Tips every part about the middle of the standing figure, sinking as it goes so a fully lying one has its middle where his feet were.
        static void Roll(PartPlacement[] into, float roll)
        {
            float c = Cos(-roll);
            float s = Sin(-roll);
            float middle = StandingHeight / 2f;
            float sink = Math.Abs(s);
            for (int i = 0; i < PartCount; i++)
            {
                float y = into[i].Y - middle;
                float x = into[i].X;
                into[i].X = x * c - y * s;
                into[i].Y = x * s + y * c + middle * (1f - sink);
                into[i].Rotation -= roll;
            }
        }

        static void SolveSide(in FigurePose p, float hip, PartPlacement[] into)
        {
            float s = p.LegScale;
            Leg(into, FigurePart.NearLeg, FigurePart.NearShoe, SideNearLegX, hip, p.NearLeg, s);
            Leg(into, FigurePart.FarLeg, FigurePart.FarShoe, SideFarLegX, hip, p.FarLeg, s);

            float lean = p.Lean;
            float cl = Cos(lean);
            float sl = Sin(lean);
            Put(into, FigurePart.Torso, 0f, hip, lean, 1f, 1f);
            float shoulder = SideShoulderY + p.UpperLift;
            Put(into, FigurePart.NearArm, SideNearShoulderX * cl - shoulder * sl, hip + SideNearShoulderX * sl + shoulder * cl, lean - p.NearArm, 1f, 1f);
            Put(into, FigurePart.FarArm, SideFarShoulderX * cl - shoulder * sl, hip + SideFarShoulderX * sl + shoulder * cl, lean - p.FarArm, 1f, 1f);
            float head = SideHeadY + p.UpperLift;
            Put(into, FigurePart.Head, SideHeadX * cl - head * sl, hip + SideHeadX * sl + head * cl, lean, 1f, 1f);
            Lens(into);
        }

        static void Leg(PartPlacement[] into, FigurePart leg, FigurePart shoe, float x, float hip, float angle, float s)
        {
            Put(into, leg, x, hip, -angle, 1f, s);
            Put(into, shoe, x - Sin(angle) * FootLength * s, hip - Cos(angle) * FootLength * s, 0f, 1f, 1f);
        }

        // k is +1 seen from the front and -1 from behind; a limb swinging toward the viewer shortens by depthSwing.
        static void SolveDepth(in FigurePose p, float k, float hip, AnimConfig c, PartPlacement[] into)
        {
            float d = c.depthSwing;
            float m = c.minLimbScale;
            DepthLeg(into, FigurePart.NearLeg, FigurePart.NearShoe, -DepthLegX * k, hip, p.NearLeg, p.LegScale, k, d, m);
            DepthLeg(into, FigurePart.FarLeg, FigurePart.FarShoe, DepthLegX * k, hip, p.FarLeg, p.LegScale, k, d, m);

            // Leaning toward the viewer shortens the torso; from behind a lean either way does, since the top is then away or toward them.
            float tilt = k > 0f ? k * Sin(p.Lean) : Math.Abs(Sin(p.Lean));
            float ts = Math.Min(1f, Math.Max(m, Cos(p.Lean) - d * tilt));
            Put(into, FigurePart.Torso, 0f, hip, 0f, 1f, ts);
            float shoulder = hip + DepthShoulderY * ts + p.UpperLift;
            DepthArm(into, FigurePart.NearArm, -DepthArmX * k, shoulder, p.NearArm - p.Lean, p.ArmSpread, k, d, m);
            DepthArm(into, FigurePart.FarArm, DepthArmX * k, shoulder, p.FarArm - p.Lean, p.ArmSpread, k, d, m);
            Put(into, FigurePart.Head, 0f, hip + DepthHeadY * ts + p.UpperLift, 0f, 1f, 1f);
            Lens(into);
        }

        static void DepthLeg(PartPlacement[] into, FigurePart leg, FigurePart shoe, float x, float hip, float angle, float s, float k, float d, float m)
        {
            float q = s * Limit(Cos(angle) + k * d * Sin(angle), m);
            Put(into, leg, x, hip, 0f, 1f, q);
            Put(into, shoe, x, hip - FootLength * q, 0f, 1f, 1f);
        }

        static void DepthArm(PartPlacement[] into, FigurePart arm, float x, float y, float angle, float spread, float k, float d, float m)
        {
            // Only an arm raised past the horizontal flips; a backward swing just shortens.
            float scale = Math.Max(Math.Abs(Cos(angle) + k * d * Sin(angle)), m) * (Cos(angle) < 0f ? -1f : 1f);
            Put(into, arm, x, y, -spread * Math.Sign(scale) * (x < 0f ? 1f : -1f), 1f, scale);
        }

        // The lens rides the end of the near arm, so it is placed from the arm before any mirroring.
        static void Lens(PartPlacement[] into)
        {
            PartPlacement arm = into[(int)FigurePart.NearArm];
            float reach = TorchLength * arm.ScaleY;
            Put(into, FigurePart.Lens, arm.X + reach * Sin(arm.Rotation), arm.Y - reach * Cos(arm.Rotation), arm.Rotation, 1f, 1f);
        }

        static void Mirror(PartPlacement[] into)
        {
            for (int i = 0; i < PartCount; i++)
            {
                into[i].X = -into[i].X;
                into[i].Rotation = -into[i].Rotation;
                into[i].ScaleX = -into[i].ScaleX;
            }
        }

        // Keeps the sign, since a negative scale is an arm raised past the shoulder, and floors the size so a limb never vanishes.
        static float Limit(float v, float min) => v < 0f ? Math.Min(v, -min) : Math.Max(v, min);

        static void Put(PartPlacement[] into, FigurePart part, float x, float y, float rotation, float scaleX, float scaleY)
        {
            into[(int)part] = new PartPlacement { X = x, Y = y, Rotation = rotation, ScaleX = scaleX, ScaleY = scaleY };
        }

        static float Sin(float degrees) => (float)Math.Sin(degrees * DegreesToRadians);

        static float Cos(float degrees) => (float)Math.Cos(degrees * DegreesToRadians);
    }
}
