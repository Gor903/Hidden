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

        public static IReadOnlyList<PartArt> All() => Shared().Concat(Mail()).Concat(Cooking()).ToList();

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
    }
}
