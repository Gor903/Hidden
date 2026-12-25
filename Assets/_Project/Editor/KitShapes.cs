using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Editor
{
    // The escape items, the dollar bill and what a broken bottle leaves; they sit on the shop's atlas, because the level's is full.
    public static class KitShapes
    {
        const float NoClip = float.PositiveInfinity;
        const float KnifeTilt = 40f;

        static readonly Rgba White = Rgba.Hex("#ffffff");
        static readonly Rgba Steel = Rgba.Hex("#c9ced8");
        static readonly Rgba Spark = Rgba.Hex("#9BE8FF");
        static readonly Rgba GunLight = Rgba.Hex("#8d96a8");
        static readonly Rgba GunDark = Rgba.Hex("#69748a");
        static readonly Rgba Bill = Rgba.Hex("#2F9E4F");
        static readonly Rgba BillInk = Rgba.Hex("#F4FFF2");

        static Shape R(float x, float y, float w, float h, float radius, string color) => new Shape(false, x, y, x + w, y + h, radius, NoClip, Rgba.Hex(color));

        static Shape E(float cx, float cy, float rx, float ry, Rgba color) => new Shape(true, cx - rx, cy - ry, cx + rx, cy + ry, 0f, NoClip, color);

        // A thick line with round ends and joints.
        static IEnumerable<Shape> Stroke(Rgba color, float width, params float[] points)
        {
            for (int i = 0; i + 3 < points.Length; i += 2) yield return ShapePath.Line(points[i], points[i + 1], points[i + 2], points[i + 3], width, color);
            for (int i = 0; i < points.Length; i += 2) yield return E(points[i], points[i + 1], width / 2f, width / 2f, color);
        }

        static Shape Poly(string color, params float[] points) => Shape.Polygon(Rgba.Hex(color), points);

        static float[] Curve(float x0, float y0, float cx, float cy, float x1, float y1)
        {
            const int steps = 8;
            var points = new float[2 * (steps + 1)];
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float u = 1f - t;
                points[2 * i] = u * u * x0 + 2f * u * t * cx + t * t * x1;
                points[2 * i + 1] = u * u * y0 + 2f * u * t * cy + t * t * y1;
            }
            return points;
        }

        static float[] Turned(float degrees, params float[] points)
        {
            float cos = (float)Math.Cos(degrees * Math.PI / 180.0);
            float sin = (float)Math.Sin(degrees * Math.PI / 180.0);
            var turned = new float[points.Length];
            for (int i = 0; i < points.Length; i += 2)
            {
                turned[i] = points[i] * cos - points[i + 1] * sin;
                turned[i + 1] = points[i] * sin + points[i + 1] * cos;
            }
            return turned;
        }

        static Shape Tilted(string color, params float[] points) => Poly(color, Turned(KnifeTilt, points));

        public static IReadOnlyList<PartArt> All() => new[]
        {
            new PartArt("kit_bottle", new[]
            {
                new ShapePath(-4, -19).To(4, -19).To(4, -9).Quad(9, -5, 9, 1).To(9, 15).Quad(9, 18, 6, 18).To(-6, 18).Quad(-9, 18, -9, 15).To(-9, 1).Quad(-9, -5, -4, -9).Fill(Rgba.Hex("#5FB98A")),
                new ShapePath(0, -19).To(4, -19).To(4, -9).Quad(9, -5, 9, 1).To(9, 15).Quad(9, 18, 6, 18).To(0, 18).Fill(Rgba.Hex("#469B70")),
                R(-5, -20, 10, 4, 1.5f, "#8FD9B2"), R(-9, 2, 18, 8, 0, "#EFE6CF"), R(-6, -3, 2, 4, 1, "#C9F2DC"),
            }),
            new PartArt("kit_smoke", new[]
            {
                R(-8, -12, 16, 28, 3, "#6d7a90"), R(0, -12, 8, 28, 3, "#566175"), R(-8, -3, 16, 8, 0, "#c9ced8"), R(-5, -17, 10, 5, 1, "#3a4354"),
            }.Concat(Stroke(Steel, 2.4f, Curve(5, -15, 14, -14, 13, -4)))),
            new PartArt("kit_jammer", new[]
            {
                R(-10, -8, 20, 25, 3, "#3a4354"), R(-7, -4, 14, 8, 1, "#8FE388"), E(-4, 10, 2.2f, 2.2f, Rgba.Hex("#E24B4A")), E(4, 10, 2.2f, 2.2f, Steel),
            }.Concat(Stroke(Steel, 2.4f, 0, -8, 0, -18)).Concat(Stroke(Spark, 2f, Curve(-6, -14, -9, -18, -6, -21))).Concat(Stroke(Spark, 2f, Curve(6, -14, 9, -18, 6, -21)))),
            new PartArt("kit_shock", new[]
            {
                Poly("#F2C230", -17, -9, 9, -9, 9, 1, -3, 1, -6, 15, -14, 15, -11, 1, -17, 1),
                Poly("#D3A41C", -17, -4, 9, -4, 9, 1, -3, 1, -6, 15, -10, 15, -7, 1, -17, 1), R(9, -8, 4, 8, 0, "#23262f"),
            }.Concat(Stroke(Spark, 2f, 15, -8, 19, -5, 15, -3, 20, 0))),
            new PartArt("kit_knife", new[]
            {
                Tilted("#DDE3EC", new[] { -3.5f, 4, -3.5f, -16 }.Concat(Curve(-3.5f, -16, -3.5f, -20, 3.5f, -22)).Concat(new[] { 3.5f, 4 }).ToArray()),
                Tilted("#B5BECD", 0, 4, 0, -21, 3.5f, -22, 3.5f, 4), Tilted("#8d96a8", -6, 3, 6, 3, 6, 6, -6, 6),
                Tilted("#7A4B28", -3.5f, 6, 3.5f, 6, 3.5f, 19, 2.5f, 20, -2.5f, 20, -3.5f, 19),
            }),
            new PartArt("kit_gun", new[]
            {
                new ShapePath(-18, -10).To(18, -10).To(18, -2).To(0, -2).To(0, 2).Quad(0, 4, -3, 4).To(-6, 4).To(-8, 16).To(-17, 16).To(-14, -1).To(-18, -1).Fill(GunLight),
                new ShapePath(-18, -5).To(18, -5).To(18, -2).To(0, -2).To(0, 2).Quad(0, 4, -3, 4).To(-6, 4).To(-8, 16).To(-12, 16).To(-9, -1).To(-18, -1).Fill(GunDark),
                R(13, -13, 3, 3, 0, "#69748a"),
            }.Concat(Stroke(GunDark, 2f, Curve(-5, 4, 1, 6, 2, -1)))),
            new PartArt("ui_bill", new[]
            {
                R(-19, -12, 38, 24, 3, "#2F9E4F"), R(-16, -9, 32, 18, 2, "#57C46F"), E(0, 0, 8, 8, Bill),
                ShapePath.Arc(0, -2.3f, 2.5f, 2.1f, 90, 325, 1.7f, BillInk), ShapePath.Arc(0, 2.3f, 2.7f, 2.3f, -90, 145, 1.7f, BillInk),
                ShapePath.Line(0, -6.4f, 0, 6.6f, 1.2f, BillInk),
            }),
            // The envelope's bill is the dollar bill at half size.
            new PartArt("ui_envelope", new[]
            {
                R(-19, -12, 38, 25, 2, "#D9B98A"), Poly("#B8935F", -19, -12, 0, 4, 19, -12),
                R(-0.5f, 3, 19, 12, 1.5f, "#2F9E4F"), R(1, 4.5f, 16, 9, 1, "#57C46F"), E(9, 9, 4, 4, Bill),
                ShapePath.Arc(9, 7.85f, 1.25f, 1.05f, 90, 325, 0.85f, BillInk), ShapePath.Arc(9, 10.15f, 1.35f, 1.15f, -90, 145, 0.85f, BillInk),
                ShapePath.Line(9, 5.8f, 9, 12.3f, 0.6f, BillInk),
            }),
            new PartArt("ui_eye", new[]
            {
                new ShapePath(-20, 0).Quad(0, -20, 20, 0).Quad(0, 20, -20, 0).Fill(Rgba.Hex("#F1EFE8")), E(0, 0, 7, 7, Rgba.Hex("#26385e")),
            }.Concat(Stroke(Rgba.Hex("#E24B4A"), 4f, -17, 15, 17, -15))),
            new PartArt("ui_clock", new[]
            {
                E(0, 0, 18, 18, Rgba.Hex("#F1EFE8")), E(0, 0, 15, 15, Rgba.Hex("#2d3646")),
            }.Concat(Stroke(Rgba.Hex("#FFD98A"), 3f, 0, -9, 0, 0, 7, 4))),
            // The guard's front head without his cap and with his eyes shut, and the cap beside it.
            new PartArt("guard_headOut", new[]
            {
                E(-10, -7, 2.2f, 2.2f, Rgba.Hex("#c99573")), E(10, -7, 2.2f, 2.2f, Rgba.Hex("#c99573")), E(0, -9, 10, 10, Rgba.Hex("#d9a27c")),
                R(-2, -2.5f, 4, 1, 0, "#9c6b4e"),
            }.Concat(Stroke(Rgba.Hex("#222222"), 1.3f, Curve(-6, -7, -4, -5, -2, -7))).Concat(Stroke(Rgba.Hex("#222222"), 1.3f, Curve(2, -7, 4, -5, 6, -7)))),
            new PartArt("guard_capOff", new[]
            {
                new Shape(true, -12, -6, 12, 6, 0f, 2f, Rgba.Hex("#1c2a4a")), R(-12, 0, 24, 4, 1, "#0b0b0b"), R(-17, 2, 10, 2, 1, "#050505"), E(0, -2, 1.8f, 1.8f, Rgba.Hex("#D9B25F")),
            }),
            // White, so the level tints them.
            new PartArt("kit_shard", new[] { Poly("#ffffff", -9, 7, 0, -11, 9, 5) }),
            new PartArt("ui_ring", new[] { ShapePath.Arc(0, 0, 14.9f, 14.9f, 0, 360, 1.8f, White) }),
        };
    }
}
