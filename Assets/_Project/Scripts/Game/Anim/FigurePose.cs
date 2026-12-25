namespace Hidden.Game
{
    // One instant of a figure: angles in degrees (positive is forward), lengths in art units (positive is up).
    public readonly struct FigurePose
    {
        public const float DefaultArmSpread = 4f;

        // new FigurePose() would zero the spread and leg scale; this is the upright one.
        public static FigurePose Neutral => new FigurePose(0f);

        public readonly float NearLeg;
        public readonly float FarLeg;
        public readonly float NearArm;
        public readonly float FarArm;
        public readonly float Lean;
        public readonly float Lift;
        public readonly float UpperLift;
        public readonly float ArmSpread;
        public readonly float LegScale;
        public readonly int HeadTurn;
        // Degrees the whole figure tips toward the right of the screen about its middle; positive is clockwise.
        public readonly float Roll;

        public FigurePose(float nearLeg = 0f, float farLeg = 0f, float nearArm = 0f, float farArm = 0f, float lean = 0f,
            float lift = 0f, float upperLift = 0f, float armSpread = DefaultArmSpread, float legScale = 1f, int headTurn = 0, float roll = 0f)
        {
            NearLeg = nearLeg;
            FarLeg = farLeg;
            NearArm = nearArm;
            FarArm = farArm;
            Lean = lean;
            Lift = lift;
            UpperLift = upperLift;
            ArmSpread = armSpread;
            LegScale = legScale;
            HeadTurn = headTurn;
            Roll = roll;
        }

        public FigurePose With(float? nearArm = null, float? upperLift = null, int? headTurn = null, float? farArm = null) =>
            new FigurePose(NearLeg, FarLeg, nearArm ?? NearArm, farArm ?? FarArm, Lean, Lift, upperLift ?? UpperLift, ArmSpread, LegScale,
                headTurn ?? HeadTurn, Roll);

        public FigurePose WithRoll(float roll) =>
            new FigurePose(NearLeg, FarLeg, NearArm, FarArm, Lean, Lift, UpperLift, ArmSpread, LegScale, HeadTurn, roll);

        // A head turn is a switch of sprite, so it cannot blend and follows the pose being blended to.
        public static FigurePose Lerp(in FigurePose a, in FigurePose b, float t) => new FigurePose(
            a.NearLeg + (b.NearLeg - a.NearLeg) * t, a.FarLeg + (b.FarLeg - a.FarLeg) * t,
            a.NearArm + (b.NearArm - a.NearArm) * t, a.FarArm + (b.FarArm - a.FarArm) * t,
            a.Lean + (b.Lean - a.Lean) * t, a.Lift + (b.Lift - a.Lift) * t,
            a.UpperLift + (b.UpperLift - a.UpperLift) * t, a.ArmSpread + (b.ArmSpread - a.ArmSpread) * t,
            a.LegScale + (b.LegScale - a.LegScale) * t, b.HeadTurn, a.Roll + (b.Roll - a.Roll) * t);
    }
}
