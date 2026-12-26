using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Game;

namespace Hidden.Editor
{
    // The prison home, its people, the jobs and the laundry, on an atlas of their own; furniture is drawn at half the concept's pixels.
    public static class PrisonShapes
    {
        public const int AtlasSize = 2048;
        public const int PixelsPerUnit = 6;

        const float NoClip = float.PositiveInfinity;
        const float Half = 1f / PrisonPlan.FurniturePixels;

        // The word that names each neighbour's sprites, in the roster's order after the player.
        public static readonly string[] Neighbours = { "nico", "tom", "slick", "doc", "sam", "red", "rookie", "chef", "ed" };

        internal static Rgba H(string hex) => Rgba.Hex(hex);

        internal static Shape R(float x, float y, float w, float h, float radius, string color) => new Shape(false, x, y, x + w, y + h, radius, NoClip, H(color));

        internal static Shape E(float cx, float cy, float rx, float ry, string color, float maxY = NoClip) =>
            new Shape(true, cx - rx, cy - ry, cx + rx, cy + ry, 0f, maxY, H(color));

        internal static Shape Poly(string color, params float[] points) => Shape.Polygon(H(color), points);

        internal static IEnumerable<Shape> Stroke(string color, float width, params float[] points)
        {
            for (int i = 0; i + 3 < points.Length; i += 2) yield return ShapePath.Line(points[i], points[i + 1], points[i + 2], points[i + 3], width, H(color));
            for (int i = 0; i < points.Length; i += 2) yield return E(points[i], points[i + 1], width / 2f, width / 2f, color);
        }

        // The same as R and E, from the concept's pixels.
        static Shape Rp(float x, float y, float w, float h, float radius, string color) => R(x * Half, y * Half, w * Half, h * Half, radius * Half, color);

        static Shape Ep(float cx, float cy, float rx, float ry, string color) => E(cx * Half, cy * Half, rx * Half, ry * Half, color);

        static Shape Turned(string color, float degrees, float cx, float cy, float x, float y, float w, float h)
        {
            double a = degrees * Math.PI / 180.0;
            var points = new float[8];
            for (int i = 0; i < 4; i++)
            {
                float dx = (i == 1 || i == 2 ? x + w : x) - cx;
                float dy = (i >= 2 ? y + h : y) - cy;
                points[2 * i] = cx + dx * (float)Math.Cos(a) - dy * (float)Math.Sin(a);
                points[2 * i + 1] = cy + dx * (float)Math.Sin(a) + dy * (float)Math.Cos(a);
            }
            return Poly(color, points);
        }

        public static IReadOnlyList<PartArt> All() => People().Concat(Props()).Concat(Cell()).Concat(Jobs()).Concat(Laundry()).Concat(Things()).Concat(Signs())
            .Concat(FigureShapes.All().Where(p => p.Name.StartsWith("officer_", StringComparison.Ordinal))).ToList();

        static IEnumerable<PartArt> People()
        {
            return Person("nico", "#7d4c2e", "#643a22", "#704328", "#17100b", "#3d2214")
                .Concat(Person("tom", "#dcae8c", "#c2926f", "#c99573", "#b9bcc4", "#8a5a42",
                    new ShapePath(-9.6f, -6).Quad(-9, 3.5f, 0, 3.5f).Quad(9, 3.5f, 9.6f, -6).Quad(6, -4, 4, -4).To(-4, -4).Quad(-6, -4, -9.6f, -6).Fill(H("#b9bcc4")),
                    R(-2, -2.5f, 4, 1, 0, "#8a5a42")))
                .Concat(Person("slick", "#c58d62", "#a9744d", "#b57f56", "#a8682a", "#7a4a2f",
                    new ShapePath(-4, -4).Quad(0, -6.6f, 4, -4).Quad(0, -4.8f, -4, -4).Fill(H("#7a4a1c"))))
                .Concat(Person("doc", "#e0b08a", "#c8966f", "#d3a37c", "#5b4a3a", "#8a5a42", Glasses()))
                .Concat(Person("sam", "#54321f", "#402515", "#4a2b1a", "#0d0907", "#2a170c",
                    new ShapePath(-9.6f, -6).Quad(-9, 3, 0, 3).Quad(9, 3, 9.6f, -6).Quad(6, -4.6f, 4, -4.6f).To(-4, -4.6f).Quad(-6, -4.6f, -9.6f, -6).Fill(H("#0d0907")),
                    R(-2, -2.5f, 4, 1, 0, "#5a3524")))
                .Concat(Person("red", "#e6b897", "#cf9d7b", "#d9aa88", "#c4501f", "#8a5a42",
                    new ShapePath(-11, -10).Quad(-13, -23, 0, -23.5f).Quad(13, -23, 11, -10).Quad(8, -16, 2, -15).To(-11, -10).Fill(H("#c4501f"))))
                .Concat(Person("rookie", "#a56b43", "#8a5633", "#965f3a", "#1e130c", "#6b3f25",
                    PrisonerShapes.All().First(p => p.Name == "cap_beanie_front").Shapes))
                .Concat(Person("chef", "#c58d62", "#a9744d", "#b57f56", "#1b1512", "#7a4a2f",
                    R(-8.5f, -25, 17, 9, 3, "#F1EFE8"), R(-9, -18, 18, 5, 1, "#d5d9e0")))
                .Concat(Person("ed", "#d9a27c", "#c08a66", "#c99573", "#c9a24a", "#8a5a42"));
        }

        // Everyone stands facing out of his cell, so one view of the head is enough.
        static IEnumerable<PartArt> Person(string name, string skin, string shade, string ear, string hair, string mouth, params Shape[] worn)
        {
            string id = "inmate_" + name + "_";
            // The concept's own head: dark round eyes straight on the skin, whatever the skin is.
            var head = new List<Shape>
            {
                E(-10.5f, -8, 2, 2.6f, ear), E(10.5f, -8, 2, 2.6f, ear), E(0, -9, 10.5f, 10.5f, skin), E(0, -9, 10.5f, 10.5f, hair, -12),
                R(-2.5f, -2.5f, 5, 1.2f, 0.6f, mouth), E(-4, -7.5f, 1.5f, 1.7f, "#222222"), E(4, -7.5f, 1.5f, 1.7f, "#222222"),
            };
            head.AddRange(worn);
            yield return new PartArt(id + "head", head);
            yield return new PartArt(id + "neck", new[] { R(-3.5f, -31, 7, 7, 0, shade) });
            yield return new PartArt(id + "nearHand", new[] { E(0, 22, 3.5f, 3.5f, skin) });
            yield return new PartArt(id + "farHand", new[] { E(0, 22, 3.5f, 3.5f, shade) });
        }

        static Shape[] Glasses()
        {
            var shapes = new List<Shape> { R(-1.5f, -8.3f, 3, 1.2f, 0, "#1b2230") };
            foreach (float x in new[] { -8f, 1.5f })
            {
                shapes.AddRange(new[]
                {
                    R(x - 0.6f, -10.6f, 7.7f, 1.2f, 0, "#1b2230"), R(x - 0.6f, -5.6f, 7.7f, 1.2f, 0, "#1b2230"),
                    R(x - 0.6f, -10.6f, 1.2f, 6.2f, 0, "#1b2230"), R(x + 5.9f, -10.6f, 1.2f, 6.2f, 0, "#1b2230"),
                });
            }
            return shapes.ToArray();
        }

        static IEnumerable<PartArt> Props()
        {
            var board = new List<Shape> { Rp(-34, -50, 68, 68, 3, "#5a3a20") };
            for (int i = 0; i < 16; i++) board.Add(Rp(-28 + i % 4 * 14, -44 + i / 4 * 14, 14, 14, 0, (i % 4 + i / 4) % 2 == 0 ? "#EFE6CF" : "#8a5e36"));
            board.Add(Ep(-7, -23, 5, 5, "#1b2230"));
            board.Add(Ep(7, -9, 5, 5, "#E24B4A"));
            yield return new PartArt("inmate_nico_prop", board);
            yield return new PartArt("inmate_tom_prop", new[]
            {
                Rp(-26, -50, 52, 56, 3, "#8a5e36"), Rp(-21, -42, 42, 4, 0, "#5a3a20"), Rp(-21, -24, 42, 4, 0, "#5a3a20"), Rp(-21, -6, 42, 4, 0, "#5a3a20"),
                Rp(-18, -36, 8, 12, 0, "#E24B4A"), Rp(-8, -36, 8, 12, 0, "#5CCBF5"), Rp(3, -18, 9, 12, 0, "#FFD98A"),
            });
            yield return new PartArt("inmate_slick_prop", new[]
            {
                Rp(-24, -58, 48, 66, 22, "#8d96a8"), Rp(-19, -53, 38, 56, 18, "#BFE6F7"), ShapePath.Line(-4, -10, 4, -20, 2, H("#F1EFE8")),
            });
            yield return new PartArt("inmate_doc_prop", new[]
            {
                Rp(-26, -44, 52, 52, 4, "#F1EFE8"), Rp(-6, -36, 12, 36, 0, "#E24B4A"), Rp(-18, -24, 36, 12, 0, "#E24B4A"),
            });
            yield return new PartArt("inmate_sam_prop", new[]
            {
                Rp(-44, -10, 88, 9, 3, "#8d96a8"), Rp(-50, -28, 16, 46, 3, "#3a4354"), Rp(34, -28, 16, 46, 3, "#3a4354"),
            });
            // The guitar leans to the right.
            yield return new PartArt("inmate_red_prop", new[]
            {
                Turned("#5a3a20", 20, 0, 0, -2, -33, 4, 25), Ep(3.4f, -9.4f, 17, 15, "#c98544"), Ep(-3.4f, 9.4f, 22, 19, "#c98544"), Ep(0, 0, 7, 7, "#3a2412"),
            });
            yield return new PartArt("inmate_rookie_prop", new[]
            {
                Rp(-26, -56, 52, 64, 2, "#26385e"), Ep(0, -26, 15, 15, "#FFD98A"), Ep(7, -31, 13, 13, "#26385e"),
            });
            yield return new PartArt("inmate_chef_prop", new[]
            {
                Rp(-28, -26, 56, 34, 5, "#8d96a8"), Rp(-32, -32, 64, 8, 3, "#c9ced8"), Rp(-6, -40, 12, 8, 2, "#c9ced8"),
            });
            yield return new PartArt("inmate_ed_prop", new[]
            {
                Rp(-16, -28, 7, 24, 0, "#97C459"), Rp(-1, -26, 7, 24, 0, "#97C459"), Rp(11, -30, 7, 24, 0, "#97C459"), Rp(-24, -6, 48, 14, 2, "#8a5e36"),
            });
        }

        static IEnumerable<PartArt> Cell()
        {
            yield return new PartArt("cell_bed", Bed("#5d7a99"));
            yield return new PartArt("cell_ownBed", Bed("#6E8F4B"));
            // From the cell's top left corner's height, with its pivot in the middle of its top.
            yield return new PartArt("cell_locker", new[]
            {
                Rp(-40, 40, 80, 110, 4, "#8d96a8"), Rp(-32, 48, 64, 92, 2, "#69748a"), Ep(20, 96, 4, 4, "#F1EFE8"),
            });
            // One cell's bars with the doorway left open.
            var bars = new List<Shape> { Rp(-10, 0, 20, 160, 0, "#3a4354"), Rp(-10, 262, 20, 72, 0, "#3a4354") };
            for (int y = 8; y < 334; y += 26)
                if (y < 150 || y > 262 && y < 324) bars.Add(Rp(-10, y, 20, 10, 0, "#c9ced8"));
            yield return new PartArt("cell_bars", bars);
        }

        static Shape[] Bed(string blanket) => new[]
        {
            Rp(0, 58, 98, 206, 8, "#c9ced8"), Rp(0, 132, 98, 132, 8, blanket), Rp(13, 68, 72, 42, 8, "#F1EFE8"),
        };

        static IEnumerable<PartArt> Jobs()
        {
            yield return new PartArt("job_laundry", new[]
            {
                R(-19, -20, 38, 40, 4, "#c9ced8"), R(-19, -20, 38, 8, 4, "#8d96a8"), E(0, 5, 12, 12, "#566175"), E(0, 5, 9, 9, "#6FB8E8"),
                new ShapePath(-9, 5).Quad(-4, 1, 0, 5).Quad(4, 9, 9, 5).Quad(9, 14, 0, 14).Quad(-9, 14, -9, 5).Fill(H("#E8701F")).Inside(E(0, 5, 9, 9, "#6FB8E8")),
            });
            yield return new PartArt("job_dishes", new[]
            {
                E(0, 4, 20, 14, "#8d96a8"), E(0, 2, 20, 13, "#F1EFE8"), E(0, 2, 12, 7.5f, "#d5d9e0"), E(-9, -15, 4, 4, "#9BD8F5"), E(-1, -18, 2.6f, 2.6f, "#9BD8F5"),
                E(6, -14, 3.4f, 3.4f, "#9BD8F5"),
            });
            // The plate reads H-903; the raster has no letters, so strokes write it.
            yield return new PartArt("job_workshop", new[] { R(-21, -11, 42, 22, 3, "#8d96a8"), R(-19, -9, 38, 18, 2, "#F1EFE8") }
                .Concat(Stroke("#26385e", 1.8f, -15, -4.5f, -15, 4.5f)).Concat(Stroke("#26385e", 1.8f, -10.5f, -4.5f, -10.5f, 4.5f)).Concat(Stroke("#26385e", 1.8f, -15, 0, -10.5f, 0))
                .Concat(Stroke("#26385e", 1.8f, -7.5f, 0, -5, 0))
                .Concat(Stroke("#26385e", 1.8f, 2, -0.5f, -2, -0.5f, -2, -4.5f, 2, -4.5f, 2, 4.5f, -1.5f, 4.5f))
                .Concat(Stroke("#26385e", 1.8f, 5, -4.5f, 9, -4.5f, 9, 4.5f, 5, 4.5f, 5, -4.5f))
                .Concat(Stroke("#26385e", 1.8f, 12, -4.5f, 16, -4.5f, 16, 4.5f, 12, 4.5f)).Concat(Stroke("#26385e", 1.8f, 12.5f, 0, 16, 0)));
            yield return new PartArt("job_cooking", new[] { R(-18, -5, 36, 22, 4, "#8d96a8"), R(-21, -9, 42, 6, 2, "#c9ced8") }
                .Concat(Stroke("#F1EFE8", 2f, -8, -14, -6.5f, -16, -6.5f, -18, -8, -20.5f)).Concat(Stroke("#F1EFE8", 2f, 1, -14, 2.5f, -16, 2.5f, -18, 1, -20.5f))
                .Concat(Stroke("#F1EFE8", 2f, 10, -14, 11.5f, -16, 11.5f, -18, 10, -20.5f)));
            yield return new PartArt("job_mail_room", new[] { R(-20, -13, 40, 27, 2, "#F1EFE8") }
                .Concat(Stroke("#8d96a8", 2.4f, -19, -12, 0, 4, 19, -12)).Concat(new[] { R(8, -10, 9, 9, 0, "#E24B4A") }));
            yield return new PartArt("job_library", new[]
            {
                R(-20, -16, 9, 32, 1, "#E24B4A"), R(-10, -20, 8, 36, 1, "#5CCBF5"), R(-1, -13, 9, 29, 1, "#FFD98A"), Turned("#97C459", 14, 14, 16, 9, -16, 8, 32),
                R(-22, 16, 44, 4, 1, "#8a5e36"),
            });
            yield return new PartArt("job_garden", new[]
            {
                ShapePath.Line(0, 5, 0, -10, 3, H("#6E8F4B")), new ShapePath(0, -6).Quad(-16, -8, -16, -20).Quad(-1, -19, 0, -6).Fill(H("#97C459")),
                new ShapePath(0, -4).Quad(15, -6, 16, -17).Quad(1, -16, 0, -4).Fill(H("#7fae49")), Poly("#b5653a", -12, 4, 12, 4, 9, 19, -9, 19),
            });
            yield return new PartArt("job_cleaning", Stroke("#8a5e36", 4f, 12, -20, -2, 6)
                .Concat(new[] { E(13, 16, 8, 3.4f, "#6FB8E8"), Poly("#F1EFE8", -12, 4, 6, 8, 2, 20, -18, 20) })
                .Concat(Stroke("#c9ced8", 1.6f, -11, 9, -14, 19)).Concat(Stroke("#c9ced8", 1.6f, -5, 9, -7, 19)).Concat(Stroke("#c9ced8", 1.6f, 1, 10, -1, 19)));
        }

        static IEnumerable<PartArt> Laundry()
        {
            yield return new PartArt("clothes_prisoners", Shirt("#E8701F", "#cf611a", R(-8, -3, 7, 5, 0, "#f7f5ef")));
            yield return new PartArt("clothes_sheets", Shirt("#F1EFE8", "#d2d0c8"));
            yield return new PartArt("clothes_guards", Shirt("#3b558c", "#2a3f6b", E(-5, -2, 2.4f, 2.8f, "#D9B25F")));
            // Pivot in the middle of the rim's lower edge, where the clothes stick out of it.
            yield return new PartArt("laundry_basket", new[]
            {
                Poly("#8a5e36", -67.5f, 0, 67.5f, 0, 54, 105, -54, 105), Poly("#75502e", 0, 0, 67.5f, 0, 54, 105, 0, 105), R(-72, -8, 144, 17, 4, "#a87446"),
            });
        }

        static IEnumerable<Shape> Shirt(string color, string dark, params Shape[] marks) => new[]
        {
            new ShapePath(-9, -15).To(-20, -8).To(-15, 2).To(-11, -1).To(-11, 17).To(11, 17).To(11, -1).To(15, 2).To(20, -8).To(9, -15).Quad(0, -9, -9, -15).Fill(H(color)),
            new ShapePath(0, -12).Quad(5, -12, 9, -15).To(20, -8).To(15, 2).To(11, -1).To(11, 17).To(0, 17).Fill(H(dark)),
        }.Concat(marks);

        static Shape[] KitArt(string name) => KitShapes.All().First(p => p.Name == name).Shapes;

        static Shape[] Bubble() => new[] { Rp(-52, -46, 104, 80, 12, "#F1EFE8"), Poly("#F1EFE8", 25, -6, 35, -11, 25, 4) };

        // What prisoners miss; a level draws them from here too, because the other atlases are full.
        static IEnumerable<PartArt> Things()
        {
            yield return new PartArt("thing_radio", new[]
            {
                R(-19, -8, 38, 24, 3, "#8a5e36"), E(-9, 4, 7, 7, "#3a2412"), R(3, -2, 12, 4, 1, "#FFD98A"), E(6, 9, 2.4f, 2.4f, "#F1EFE8"), E(13, 9, 2.4f, 2.4f, "#F1EFE8"),
            }.Concat(Stroke("#c9ced8", 2f, 10, -8, 18, -21)));
            yield return new PartArt("thing_letter", new[]
            {
                R(-20, -14, 40, 28, 2, "#BFE6F7"), Poly("#93C4DB", -20, -14, 0, 5, 20, -14), E(0, 3, 4.5f, 4.5f, "#E24B4A"),
            });
            yield return new PartArt("thing_book", new[]
            {
                R(-15, -20, 30, 40, 2, "#c0463c"), R(-15, -20, 6, 40, 2, "#8f2f28"), R(-9, 15, 23, 3.5f, 0, "#F1EFE8"), R(-4, -12, 14, 7, 1, "#FFD98A"),
            });
        }

        static IEnumerable<PartArt> Signs()
        {
            // The tail points right, to a prisoner standing on that side; the other row flips it.
            yield return new PartArt("sign_letter", Bubble().Concat(new[]
            {
                Rp(-26.6f, -22.8f, 53.2f, 35, 2.8f, "#D9B98A"), Poly("#B8935F", -13.3f, -11.4f, 0, -0.2f, 13.3f, -11.4f),
            }));
            // An empty bubble for a picture laid over it, so a flipped row does not mirror the dollar.
            yield return new PartArt("sign_bubble", Bubble());
            yield return new PartArt("sign_bill", KitArt("ui_bill"));
            // Over the words of a prisoner, up to him.
            yield return new PartArt("sign_pointer", new[] { Poly("#F1EFE8", -6, 1, 6, 1, 0, -5) });
            // The level's envelope, here on the prison's own texture so the home adds no other.
            yield return new PartArt("sign_gift", KitArt("ui_envelope"));
            yield return new PartArt("sign_alert", new[] { E(0, 0, 8, 8, "#E24B4A"), R(-1.2f, -5, 2.4f, 6, 0.6f, "#ffffff"), E(0, 3.8f, 1.4f, 1.4f, "#ffffff") });
        }
    }
}
