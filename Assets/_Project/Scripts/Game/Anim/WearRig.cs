using System;

namespace Hidden.Game
{
    // What can be worn over the jointed body, in the order the art is listed; a layer rides one body part and is drawn just over or under it.
    public enum WearLayer { Neck, NearHand, FarHand, Chest, RightWrist, LeftHand, LeftEar, Face, Crown }

    // Where a worn layer goes, taken from the solved body so every animation carries it along.
    public static class WearRig
    {
        public const int LayerCount = 9;
        // Room between two body parts for the layers above and below them.
        public const int OrdersPerPart = 6;

        const float HandUnits = 22f;
        const float DegreesToRadians = (float)(Math.PI / 180.0);

        // The near arm is the prisoner's right one in every view but Left, where the figure is a mirror image.
        public static FigurePart PartOf(WearLayer layer, Facing4 f)
        {
            switch (layer)
            {
                case WearLayer.Neck:
                case WearLayer.Chest: return FigurePart.Torso;
                case WearLayer.NearHand: return FigurePart.NearArm;
                case WearLayer.FarHand: return FigurePart.FarArm;
                case WearLayer.RightWrist: return f == Facing4.Left ? FigurePart.FarArm : FigurePart.NearArm;
                case WearLayer.LeftHand: return f == Facing4.Left ? FigurePart.NearArm : FigurePart.FarArm;
                default: return FigurePart.Head;
            }
        }

        public static int OrderOffset(WearLayer layer)
        {
            switch (layer)
            {
                case WearLayer.Neck: return -1;
                case WearLayer.RightWrist:
                case WearLayer.LeftHand:
                case WearLayer.Face: return 2;
                case WearLayer.Crown: return 3;
                default: return 1;
            }
        }

        // Which drawing of the layer shows, or false when it is out of sight.
        public static bool TryView(WearLayer layer, Facing4 f, int headTurn, out HeadKind view)
        {
            if (PartOf(layer, f) != FigurePart.Head)
            {
                view = f == Facing4.Front ? HeadKind.Front : f == Facing4.Back ? HeadKind.Back : HeadKind.Side;
                return true;
            }
            view = FigureRig.HeadSprite(f, headTurn, out bool mirrored);
            if (layer != WearLayer.LeftEar || view != HeadKind.Side) return true;
            return f == Facing4.Left || (f != Facing4.Right && !mirrored);
        }

        public static PartPlacement Place(WearLayer layer, Facing4 f, HeadKind view, PartPlacement[] body)
        {
            PartPlacement p = body[(int)PartOf(layer, f)];
            if (layer == WearLayer.LeftHand)
            {
                // Beads hang from the hand whichever way the arm points, and lie down with the body.
                float reach = HandUnits * p.ScaleY;
                float r = p.Rotation * DegreesToRadians;
                return new PartPlacement
                {
                    X = p.X + reach * (float)Math.Sin(r), Y = p.Y - reach * (float)Math.Cos(r),
                    Rotation = body[(int)FigurePart.Torso].Rotation, ScaleX = 1f, ScaleY = 1f,
                };
            }
            // A mirrored front head is symmetric, but an earring on it would swap ears.
            if (layer == WearLayer.LeftEar && view == HeadKind.Front) p.ScaleX = 1f;
            return p;
        }
    }
}
