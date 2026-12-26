using System.Collections.Generic;
using System.Linq;
using static Hidden.Editor.PrisonShapes;

namespace Hidden.Editor
{
    // What the jobs are played with, beside the laundry's own things; things of one job differ in outline and not only in colour.
    public static class JobShapes
    {
        public const int AtlasSize = 2048;
        public const int PixelsPerUnit = 6;

        public static IReadOnlyList<PartArt> All() => Shared().Concat(Mail()).Concat(Cooking()).Concat(Dishes()).Concat(Cleaning()).Concat(Workshop()).Concat(Library()).Concat(Garden()).ToList();

        static IEnumerable<PartArt> Shared()
        {
            yield return new PartArt("sign_tick", new[] { E(0, 0, 9, 9, "#2F9E4F") }.Concat(Stroke("#F1EFE8", 2.6f, -4.5f, 0.5f, -1.2f, 4, 5, -3.8f)));
        }

        static IEnumerable<PartArt> Mail()
        {
            // Its lower half stays empty for the cell's number.
            yield return new PartArt("mail_letter", new[] { R(-21, -15, 42, 30, 2, "#8d96a8"), R(-20, -14, 40, 28, 1.5f, "#F1EFE8") }
                .Concat(Stroke("#8d96a8", 1.6f, -19, -13, 0, -2, 19, -13)));
        }

        static IEnumerable<PartArt> Cooking()
        {
            yield return new PartArt("food_carrot", new[]
            {
                new ShapePath(-7, -8).Quad(0, -13, 7, -8).Quad(6, 8, 0, 21).Quad(-6, 8, -7, -8).Fill(H("#E8701F")),
                ShapePath.Line(-6, -2, -1, -1, 1.4f, H("#b9540f")), ShapePath.Line(6, 4, 1, 5, 1.4f, H("#b9540f")),
                new ShapePath(0, -9).Quad(-10, -12, -9, -21).Quad(-1, -19, 0, -9).Fill(H("#6E8F4B")), new ShapePath(0, -9).Quad(10, -12, 9, -21).Quad(1, -19, 0, -9).Fill(H("#97C459")),
            });
            yield return new PartArt("food_onion", new[]
            {
                new ShapePath(-2, -20).To(2, -20).Quad(3, -12, 10, -8).Quad(19, 0, 14, 10).Quad(8, 17, 0, 17).Quad(-8, 17, -14, 10).Quad(-19, 0, -10, -8).Quad(-3, -12, -2, -20).Fill(H("#c98fb0")),
            }.Concat(Stroke("#9c5f85", 1.4f, 0, -12, -7, 2, -4, 15)).Concat(Stroke("#9c5f85", 1.4f, 0, -12, 7, 2, 4, 15)).Concat(Stroke("#d8c7a0", 1.4f, -3, 17, -5, 21)).Concat(Stroke("#d8c7a0", 1.4f, 3, 17, 5, 21)));
            yield return new PartArt("food_fish", new[]
            {
                Poly("#5b86a3", 9, 0, 22, -10, 22, 10), E(-3, 0, 18, 10, "#8fbcd6"), Poly("#5b86a3", -4, -9, 6, -9, 4, -15), E(-13, -2, 1.8f, 1.8f, "#1b2230"),
            }.Concat(Stroke("#5b86a3", 1.4f, -7, -6, -5, 0, -7, 6)));
            yield return new PartArt("food_mushroom", new[]
            {
                R(-5, -2, 10, 20, 4, "#EFE6CF"), new ShapePath(-20, 2).Quad(-18, -18, 0, -18).Quad(18, -18, 20, 2).Quad(0, 6, -20, 2).Fill(H("#a87446")),
                E(-8, -7, 3, 2.4f, "#EFE6CF"), E(3, -11, 3, 2.2f, "#EFE6CF"), E(10, -4, 2.6f, 2, "#EFE6CF"),
            });
            yield return new PartArt("food_cheese", new[]
            {
                Poly("#FFD98A", -20, -2, 12, -15, 20, -2), R(-20, -2, 40, 17, 0, "#F0B94A"), E(-9, 7, 4, 4, "#c98f28"), E(6, 4, 3, 3, "#c98f28"), E(13, 11, 2.4f, 2.4f, "#c98f28"),
            });
            yield return new PartArt("food_salt", new[]
            {
                E(0, -14, 8, 7, "#c9ced8"), Poly("#F1EFE8", -8, -13, 8, -13, 12, 19, -12, 19), Poly("#d5d2c6", 0, -13, 8, -13, 12, 19, 0, 19), R(-9, -14, 18, 4, 1, "#8d96a8"),
                E(-3, -18, 1, 1, "#566175"), E(0, -19, 1, 1, "#566175"), E(3, -18, 1, 1, "#566175"),
            }.Concat(Stroke("#26385e", 2f, 3, 0, -3, 0, -3, 5, 3, 5, 3, 10, -3, 10)));
            // Its pivot is the middle of the foot.
            yield return new PartArt("cook_pot", new[]
            {
                R(-34, -28, 68, 7, 3, "#69748a"), R(-26, -36, 52, 36, 6, "#8d96a8"), R(0, -36, 26, 36, 6, "#7b8598"), R(0, -36, 10, 36, 0, "#7b8598"),
                E(0, -36, 28, 6, "#c9ced8"), E(0, -36, 24, 4, "#c0602c"),
            }.Concat(Stroke("#a87446", 3f, 8, -36, 18, -56)));
        }

        static IEnumerable<PartArt> Dishes()
        {
            yield return new PartArt("dish_plate", new[] { E(0, 0, 40, 40, "#8d96a8"), E(0, -1, 40, 39, "#F1EFE8"), E(0, 0, 28, 28, "#d5d9e0"), E(0, 1, 27, 26, "#e6e8ec") });
            yield return new PartArt("dish_sponge", new[] { R(-15, -10, 30, 20, 4, "#c98f28"), R(-15, -10, 30, 14, 4, "#FFD98A"), E(-7, -5, 1.8f, 1.8f, "#c98f28"), E(3, -2, 1.6f, 1.6f, "#c98f28"), E(9, -6, 1.4f, 1.4f, "#c98f28"),
                E(-14, 9, 5, 5, "#BFE6F7"), E(-6, 12, 4, 4, "#BFE6F7"), E(12, 10, 5, 5, "#BFE6F7") });
            // Every spot's drawing reaches 20 units from its middle, so its size on the screen is the rules' size.
            yield return new PartArt("dish_sauce", new[] { E(-3, 2, 15, 13, "#a83a2a"), E(9, -7, 9, 8, "#a83a2a"), E(12, 10, 6, 5, "#a83a2a"), E(-13, -11, 5, 5, "#a83a2a"), E(-5, 0, 7, 5, "#c0563f") });
            yield return new PartArt("dish_crumbs", new[]
            {
                Poly("#8a5e36", -16, -8, -7, -15, -4, -5, -11, 0), Poly("#8a5e36", 2, -17, 13, -14, 9, -5), Poly("#75502e", -4, 0, 7, -1, 9, 9, -2, 10), Poly("#75502e", -17, 7, -9, 5, -8, 15, -14, 16),
                Poly("#8a5e36", 12, 3, 19, 6, 13, 13), Poly("#8a5e36", 2, 14, 9, 13, 6, 19),
            });
            yield return new PartArt("dish_grease", new[] { E(0, 0, 19, 12, "#c98f28"), E(-9, 8, 8, 8, "#c98f28"), E(9, -9, 8, 7, "#c98f28"), E(0, 0, 12, 6, "#e0b050") });
        }

        static IEnumerable<PartArt> Cleaning()
        {
            yield return new PartArt("clean_window", new[]
            {
                R(-24, -20, 48, 40, 2, "#2d3646"), R(-21, -17, 42, 34, 1, "#6FB8E8"), E(10, -7, 5, 5, "#FFD98A"), R(-14, -17, 3, 34, 0, "#c9ced8"), R(-5, -17, 3, 34, 0, "#c9ced8"), R(4, -17, 3, 34, 0, "#c9ced8"),
                R(13, -17, 3, 34, 0, "#c9ced8"),
            });
            yield return new PartArt("clean_bucket", new[]
            {
                ShapePath.Arc(0, -30, 17, 16, 180, 360, 2, H("#c9ced8")), Poly("#8d96a8", -20, -30, 20, -30, 15, 0, -15, 0), Poly("#7b8598", 0, -30, 20, -30, 15, 0, 0, 0), E(0, -30, 20, 5, "#c9ced8"), E(0, -30, 17, 3.4f, "#6FB8E8"),
            });
            // Its pivot is the middle of the head, which is what wipes.
            yield return new PartArt("clean_mop", Stroke("#8a5e36", 4f, 0, -8, 16, -44)
                .Concat(new[] { Poly("#F1EFE8", -12, -6, 12, -6, 15, 9, -15, 9), R(-9, -10, 18, 5, 2, "#8d96a8") })
                .Concat(Stroke("#c9ced8", 1.6f, -6, -3, -8, 7)).Concat(Stroke("#c9ced8", 1.6f, 0, -3, 0, 7)).Concat(Stroke("#c9ced8", 1.6f, 6, -3, 8, 7)));
            yield return new PartArt("clean_mud", new[] { E(-2, 1, 16, 12, "#8a5e36"), E(11, -9, 7, 6, "#8a5e36"), E(-13, -11, 5, 4, "#8a5e36"), E(13, 11, 6, 5, "#8a5e36"), E(-4, 0, 8, 5, "#a87446") });
            yield return new PartArt("clean_puddle", new[] { E(0, 2, 20, 11, "#6FB8E8"), E(-7, -5, 10, 8, "#6FB8E8"), E(-6, -4, 6, 3, "#BFE6F7") });
            yield return new PartArt("clean_prints", new[]
            {
                E(-10, -7, 7, 10, "#c9ced8"), E(-9, 8, 5.5f, 5.5f, "#c9ced8"), E(10, -3, 7, 10, "#c9ced8"), E(11, 12, 5.5f, 5.5f, "#c9ced8"),
            });
        }

        static IEnumerable<PartArt> Workshop()
        {
            // Its middle stays empty for the number.
            yield return new PartArt("work_plate", new[]
            {
                R(-30, -16, 60, 32, 4, "#8d96a8"), R(-28.5f, -14.5f, 57, 29, 3, "#F1EFE8"), E(-24, 0, 1.4f, 1.4f, "#8d96a8"), E(24, 0, 1.4f, 1.4f, "#8d96a8"),
            });
            // Its pivot is the middle of the lower edge, which is what stamps.
            yield return new PartArt("work_press", new[]
            {
                R(-6, -38, 12, 26, 1, "#c9ced8"), R(0, -38, 6, 26, 1, "#a9b0bf"), R(-26, -14, 52, 9, 2, "#69748a"), R(-24, -6, 48, 6, 1, "#566175"), R(-34, -46, 68, 10, 3, "#69748a"), E(-28, -41, 1.8f, 1.8f, "#c9ced8"), E(28, -41, 1.8f, 1.8f, "#c9ced8"),
            });
        }

        // The spines differ in height and pattern; the pale label is for the number, and the pivot is the middle of the foot.
        static IEnumerable<PartArt> Library()
        {
            yield return new PartArt("book_bands", Spine("#a83a2a", "#8c2f22", 120).Concat(new[] { R(-13, -106, 26, 4, 0, "#FFD98A"), R(-13, -98, 26, 4, 0, "#FFD98A"), R(-13, -46, 26, 4, 0, "#FFD98A") }));
            yield return new PartArt("book_star", Spine("#26628f", "#1f5177", 108).Concat(new[] { Poly("#F1EFE8", 0, -98, 3, -90, 11, -90, 5, -85, 7, -77, 0, -82, -7, -77, -5, -85, -11, -90, -3, -90) }));
            yield return new PartArt("book_stripe", Spine("#4f7a3a", "#41652f", 114).Concat(new[] { R(-7, -108, 3, 64, 0, "#EFE6CF"), R(4, -108, 3, 64, 0, "#EFE6CF") }));
        }

        static IEnumerable<Shape> Spine(string colour, string shade, float height)
        {
            yield return R(-13, -height, 26, height, 3, colour);
            yield return R(7, -height, 6, height, 3, shade);
            yield return R(-12, -36, 24, 26, 2, "#F1EFE8");
        }

        // All stand on the middle of the same pot's foot.
        static IEnumerable<PartArt> Garden()
        {
            yield return new PartArt("garden_fresh", Stroke("#4f7a3a", 2.4f, 0, -18, 0, -38).Concat(new[]
            {
                new ShapePath(0, -20).Quad(-18, -22, -19, -38).Quad(-4, -36, 0, -20).Fill(H("#6E8F4B")), new ShapePath(0, -20).Quad(18, -22, 19, -38).Quad(4, -36, 0, -20).Fill(H("#97C459")),
                new ShapePath(0, -32).Quad(-9, -42, 0, -52).Quad(9, -42, 0, -32).Fill(H("#97C459")),
            }).Concat(Pot()));
            yield return new PartArt("garden_thirsty", Stroke("#8f8a3f", 2.4f, 0, -18, 0, -30, 5, -36).Concat(new[]
            {
                new ShapePath(0, -24).Quad(-16, -32, -22, -8).Quad(-8, -12, 0, -24).Fill(H("#a89f45")), new ShapePath(0, -26).Quad(16, -34, 23, -9).Quad(9, -13, 0, -26).Fill(H("#c2b85a")),
                new ShapePath(4, -36).Quad(14, -40, 15, -25).Quad(6, -26, 4, -36).Fill(H("#c2b85a")),
            }).Concat(Pot()));
            yield return new PartArt("garden_dry", Stroke("#75502e", 2.2f, 0, -18, 0, -32, 7, -40).Concat(Stroke("#75502e", 1.8f, 0, -26, -8, -33)).Concat(new[]
            {
                E(-20, -2, 5, 2, "#8a5e36"), E(21, -2, 5, 2, "#8a5e36"),
            }).Concat(Pot()));
            yield return new PartArt("garden_bloom", Stroke("#4f7a3a", 2.4f, 0, -18, 0, -42).Concat(new[]
            {
                new ShapePath(0, -20).Quad(-18, -20, -20, -32).Quad(-5, -32, 0, -20).Fill(H("#6E8F4B")), new ShapePath(0, -20).Quad(18, -20, 20, -32).Quad(5, -32, 0, -20).Fill(H("#97C459")),
                E(0, -49, 5, 5, "#f2a7bd"), E(9, -42, 5, 5, "#f2a7bd"), E(6, -32, 5, 5, "#f2a7bd"), E(-6, -32, 5, 5, "#f2a7bd"), E(-9, -42, 5, 5, "#f2a7bd"), E(0, -40, 5, 5, "#FFD98A"),
            }).Concat(Pot()));
            // Its pivot is the rose of the spout, which is where the finger is; the body lies up and to the right.
            yield return new PartArt("garden_can", new[] { ShapePath.Arc(36, -20, 13, 12, 270, 450, 3f, H("#566175")) }.Concat(Stroke("#8d96a8", 4f, 3, -4, 16, -12))
                .Concat(new[] { Poly("#8d96a8", 14, -32, 36, -32, 38, -8, 12, -8), Poly("#7b8598", 26, -32, 36, -32, 38, -8, 26, -8), E(25, -32, 11, 3, "#c9ced8"), Poly("#69748a", -4, -4, 3, -9, 5, -2, 0, 2) }));
            yield return new PartArt("garden_drops", new[] { E(-5, 5, 1.8f, 3, "#BFE6F7"), E(1, 9, 1.8f, 3, "#6FB8E8"), E(-1, 17, 1.8f, 3, "#BFE6F7"), E(5, 15, 1.8f, 3, "#6FB8E8") });
        }

        static IEnumerable<Shape> Pot()
        {
            yield return Poly("#b5653a", -13, -18, 13, -18, 10, 0, -10, 0);
            yield return R(-15, -21, 30, 6, 1.5f, "#c97a4c");
        }
    }
}
