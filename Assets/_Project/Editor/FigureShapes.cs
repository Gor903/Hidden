using System.Collections.Generic;
using System.Linq;

namespace Hidden.Editor
{
    // One sprite of the atlas: its name and the shapes that draw it, in painting order.
    public sealed class PartArt
    {
        public readonly string Name;
        public readonly Shape[] Shapes;

        public PartArt(string name, IEnumerable<Shape> shapes)
        {
            Name = name;
            Shapes = shapes.ToArray();
        }
    }

    // The shape tables of every figure part, y down with the pivot at (0, 0): a leg hangs from its hip, a head sits on its neck.
    public static class FigureShapes
    {
        const float NoClip = float.PositiveInfinity;
        const float DashLength = 4f;
        const float DashGap = 4f;
        const float DashThickness = 1.5f;
        const float BoxHalfWidth = 22f;
        const float BoxHeight = 60f;

        static readonly Rgba White = Rgba.Hex("#ffffff");
        static readonly Rgba Skin = Rgba.Hex("#d9a27c");
        static readonly Rgba SkinShade = Rgba.Hex("#c08a66");
        static readonly Rgba Ear = Rgba.Hex("#c99573");
        static readonly Rgba Hair = Rgba.Hex("#2a1a10");
        static readonly Rgba Eye = Rgba.Hex("#222222");
        static readonly Rgba Mouth = Rgba.Hex("#9c6b4e");
        static readonly Rgba Cap = Rgba.Hex("#142038");
        static readonly Rgba Brim = Rgba.Hex("#0b0b0b");
        static readonly Rgba Gold = Rgba.Hex("#D9B25F");
        static readonly Rgba Orange = Rgba.Hex("#E8701F");
        static readonly Rgba Navy = Rgba.Hex("#26385e");

        public static IReadOnlyList<PartArt> All()
        {
            var parts = new List<PartArt>();
            parts.AddRange(Prisoner());
            parts.AddRange(Officer());
            parts.Add(new PartArt("lens", new[] { R(-2, 0, 2, 2, 0, White) }));
            parts.Add(new PartArt("badgeQuestion", BadgeQuestion()));
            parts.Add(new PartArt("badgeAlert", BadgeAlert()));
            parts.Add(new PartArt("hideOutline", DashedBox()));
            parts.Add(new PartArt("cameraBody", new[]
            {
                R(-11, -6, 11, 10, 3, Rgba.Hex("#d1d4d8")), R(-11, 6, 11, 10, 0, Rgba.Hex("#9aa3ae")), E(0, 13, 4, 4, Rgba.Hex("#1b1b2e")),
            }));
            return parts;
        }

        static Shape R(float x0, float y0, float x1, float y1, float radius, Rgba color) =>
            new Shape(false, x0, y0, x1, y1, radius, NoClip, color);

        static Shape E(float cx, float cy, float rx, float ry, Rgba color, float maxY = NoClip) =>
            new Shape(true, cx - rx, cy - ry, cx + rx, cy + ry, 0f, maxY, color);

        static Shape[] Leg(Rgba c) => new[] { R(-4, 0, 4, 30, 4, c) };

        static Shape[] Arm(Rgba c, Rgba hand) => new[] { R(-3.5f, 0, 3.5f, 22, 3.5f, c), E(0, 22, 3.5f, 3.5f, hand) };

        static Shape[] Shoe(Rgba c) => new[] { R(-7, -2, 4, 3, 2, c) };

        static Shape[] ShoeFront(Rgba c) => new[] { R(-4.5f, -2, 4.5f, 3, 2, c) };

        static IEnumerable<PartArt> Prisoner()
        {
            Rgba body = Orange;
            Rgba shade = Rgba.Hex("#cf611a");
            Rgba dark = Rgba.Hex("#b8541a");
            Rgba stripe = Rgba.Hex("#f2f2f2");
            Rgba tag = Rgba.Hex("#333333");
            yield return new PartArt("prisoner_nearLeg", Leg(Rgba.Hex("#d8661c")));
            yield return new PartArt("prisoner_farLeg", Leg(dark));
            yield return new PartArt("prisoner_nearArm", Arm(body, Skin));
            yield return new PartArt("prisoner_farArm", Arm(dark, SkinShade));
            yield return new PartArt("prisoner_nearShoe", Shoe(Rgba.Hex("#e6e6e6")));
            yield return new PartArt("prisoner_farShoe", Shoe(Rgba.Hex("#bdbdbd")));
            yield return new PartArt("prisoner_nearShoeFront", ShoeFront(Rgba.Hex("#e6e6e6")));
            yield return new PartArt("prisoner_farShoeFront", ShoeFront(Rgba.Hex("#cfcfcf")));
            yield return new PartArt("prisoner_torsoSide", TorsoSide(body, shade).Concat(new[] { R(-7, -20, -1, -16, 0, stripe) }));
            yield return new PartArt("prisoner_torsoFront", TorsoFront(body, shade).Concat(new[] { R(-9, -18, -2, -13, 0, stripe), R(-7.5f, -16, -3.5f, -15, 0, tag) }));
            yield return new PartArt("prisoner_torsoBack", TorsoBack(body, shade).Concat(new[] { R(-6, -20, 6, -13, 0, stripe), R(-4, -17, 4, -16, 0, tag) }));
            yield return new PartArt("prisoner_headSide", new[] { E(0, -9, 10, 10, Hair), E(-2, -7, 8.5f, 8.5f, Skin) }.Concat(FaceSide()));
            yield return new PartArt("prisoner_headFront", Ears().Concat(new[]
            {
                E(0, -9, 10, 10, Skin), E(0, -9, 10.3f, 10.3f, Hair, -12), E(-3.6f, -7, 1.3f, 1.3f, Eye), E(3.6f, -7, 1.3f, 1.3f, Eye),
                R(-2, -3.5f, 2, -2.5f, 0, Mouth),
            }));
            yield return new PartArt("prisoner_headBack", Ears().Concat(new[] { E(0, -9, 10, 10, Skin), E(0, -9, 10.3f, 10.3f, Hair, -5) }));
        }

        static IEnumerable<PartArt> Officer()
        {
            Rgba body = Navy;
            Rgba shade = Rgba.Hex("#1a2744");
            Rgba shoe = Rgba.Hex("#0a0a0a");
            Rgba pocket = Rgba.Hex("#111111");
            yield return new PartArt("officer_nearLeg", Leg(Rgba.Hex("#1c2840")));
            yield return new PartArt("officer_farLeg", Leg(Rgba.Hex("#121a2e")));
            yield return new PartArt("officer_nearArm", new[] { R(-2, 19, 2, 28, 1, Rgba.Hex("#4a5260")) }.Concat(Arm(body, Skin)));
            yield return new PartArt("officer_farArm", Arm(shade, SkinShade));
            yield return new PartArt("officer_nearShoe", Shoe(shoe));
            yield return new PartArt("officer_farShoe", Shoe(shoe));
            yield return new PartArt("officer_nearShoeFront", ShoeFront(shoe));
            yield return new PartArt("officer_farShoeFront", ShoeFront(shoe));
            yield return new PartArt("officer_torsoSide", TorsoSide(body, shade).Concat(new[] { E(-4, -18, 2, 2, Gold), R(-8, -4, 8, 0, 0, Brim) }));
            yield return new PartArt("officer_torsoFront", TorsoFront(body, shade).Concat(Epaulettes()).Concat(new[]
            {
                E(-6, -18, 2.2f, 2.2f, Gold), R(3, -22, 6, -17, 0, pocket), R(3, -15, 9, -13, 0, Rgba.Hex("#cfcfcf")),
                R(-11, -4, 11, 0, 0, Brim), R(-2, -4, 2, 0, 0, Rgba.Hex("#9aa3ae")),
            }));
            yield return new PartArt("officer_torsoBack", TorsoBack(body, shade).Concat(Epaulettes()).Concat(new[]
            {
                R(-8, -19, 8, -15, 0, Rgba.Hex("#2f4470")), R(-11, -4, 11, 0, 0, Brim),
            }));
            yield return new PartArt("officer_headSide", new[]
            {
                E(0, -9, 10, 10, Skin), E(1, -17, 11, 5, Cap), R(-10, -17, 11, -13, 0, Brim), E(-11, -14, 6, 2, Rgba.Hex("#050505")),
            }.Concat(FaceSide()));
            yield return new PartArt("officer_headFront", Ears().Concat(new[]
            {
                E(0, -9, 10, 10, Skin), E(0, -17, 12, 6, Cap), R(-11, -16, 11, -12, 0, Brim), E(0, -11.5f, 9.5f, 2, Rgba.Hex("#050505")),
                E(0, -18, 2, 2, Gold), E(-3.6f, -6, 1.3f, 1.3f, Eye), E(3.6f, -6, 1.3f, 1.3f, Eye), R(-2, -2.5f, 2, -1.5f, 0, Mouth),
            }));
            yield return new PartArt("officer_headBack", new[] { E(-10, -7, 2.2f, 2.2f, Ear), E(10, -7, 2.2f, 2.2f, Ear) }.Concat(new[]
            {
                E(0, -9, 10, 10, Ear), E(0, -9, 10.2f, 10.2f, Hair, -5), E(0, -17, 12, 6, Cap), R(-11, -16, 11, -12, 0, Brim),
            }));
        }

        static Shape[] TorsoSide(Rgba body, Rgba shade) =>
            new[] { R(-5, -31, 2, -25, 0, SkinShade), R(-8, -26, 8, 3, 6, body), R(0, -26, 8, 3, 3, shade) };

        static Shape[] TorsoFront(Rgba body, Rgba shade) =>
            new[] { R(-3.5f, -31, 3.5f, -24, 0, SkinShade), R(-11, -26, 11, 3, 5, body), R(0, -26, 11, 3, 5, shade), R(0, -26, 5, 3, 0, shade) };

        static Shape[] TorsoBack(Rgba body, Rgba shade) =>
            new[] { R(-3.5f, -31, 3.5f, -24, 0, SkinShade), R(-11, -26, 11, 3, 5, body), R(-11, -26, 0, 3, 5, shade), R(-5, -26, 0, 3, 0, shade) };

        static Shape[] Epaulettes() => new[] { R(-10, -25, -4, -23, 0, Cap), R(4, -25, 10, -23, 0, Cap) };

        static Shape[] Ears() => new[] { E(-10, -7, 2.2f, 2.2f, Ear), E(10, -7, 2.2f, 2.2f, Ear) };

        static Shape[] FaceSide() => new[] { E(6, -7, 2.3f, 2.3f, SkinShade), E(-10, -7, 2, 2, Skin), E(-6, -10, 1.3f, 1.3f, Eye) };

        static Shape[] BadgeQuestion()
        {
            Rgba amber = Rgba.Hex("#EF9F27");
            Rgba ink = Rgba.Hex("#412402");
            return new[]
            {
                E(0, 0, 8, 8, amber), E(0, -2.5f, 3.6f, 3.6f, ink), E(0, -2.5f, 1.9f, 1.9f, amber), R(-4, -2.5f, 0, 1.5f, 0, amber),
                R(-0.9f, 0.4f, 0.9f, 3, 0, ink), E(0, 5, 1.1f, 1.1f, ink),
            };
        }

        static Shape[] BadgeAlert() => new[]
        {
            E(0, 0, 8, 8, Rgba.Hex("#E24B4A")), R(-1.1f, -5.5f, 1.1f, 2, 1, White), E(0, 4.8f, 1.3f, 1.3f, White),
        };

        // Dashes sit inside the box so the sprite's bounds are the box itself.
        static IEnumerable<Shape> DashedBox()
        {
            float pitch = DashLength + DashGap;
            for (float x = -BoxHalfWidth; x < BoxHalfWidth; x += pitch)
            {
                float x1 = System.Math.Min(x + DashLength, BoxHalfWidth);
                yield return R(x, -BoxHeight, x1, -BoxHeight + DashThickness, 0, White);
                yield return R(x, -DashThickness, x1, 0, 0, White);
            }
            for (float y = -BoxHeight; y < 0; y += pitch)
            {
                float y1 = System.Math.Min(y + DashLength, 0f);
                yield return R(-BoxHalfWidth, y, -BoxHalfWidth + DashThickness, y1, 0, White);
                yield return R(BoxHalfWidth - DashThickness, y, BoxHalfWidth, y1, 0, White);
            }
        }
    }
}
