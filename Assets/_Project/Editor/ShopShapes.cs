using System.Collections.Generic;
using System.Linq;

namespace Hidden.Editor
{
    // Pictures only the shop needs: card icons of the extras, the arrows, a disc for light and shadow, and the cell window behind the prisoner.
    public static class ShopShapes
    {
        static readonly Rgba White = Rgba.Hex("#ffffff");
        static readonly Rgba Gold = Rgba.Hex("#E3B341");
        static readonly Rgba GoldDark = Rgba.Hex("#A87A1C");
        static readonly Rgba GoldLight = Rgba.Hex("#FFE08A");
        static readonly Rgba Grey = Rgba.Hex("#7b879c");
        static readonly Rgba Frame = Rgba.Hex("#2d3646");

        static Shape R(float x0, float y0, float x1, float y1, Rgba color) => new Shape(false, x0, y0, x1, y1, 0f, float.PositiveInfinity, color);

        static Shape Disc(float cx, float cy, float r, Rgba color) => new Shape(true, cx - r, cy - r, cx + r, cy + r, 0f, float.PositiveInfinity, color);

        public static IReadOnlyList<PartArt> All() => new[]
        {
            new PartArt("icon_none", new[] { ShapePath.Arc(0, 0, 7, 7, 0, 360, 1.6f, Grey), ShapePath.Line(-5, 5, 5, -5, 1.6f, Grey) }),
            new PartArt("icon_bracelet", new[]
            {
                ShapePath.Arc(0, 0, 10, 7, 180, 360, 3.4f, GoldDark), ShapePath.Arc(0, 0, 10, 7, 0, 180, 4.4f, Gold),
                ShapePath.Arc(0, 0, 10, 7, 96, 143, 1.4f, GoldLight),
            }),
            new PartArt("icon_beads", PrisonerShapes.BeadLoop(0, -1, 8, 8.6f, 1.6f, 17)),
            new PartArt("icon_earring", new[]
            {
                ShapePath.Arc(0, 0, 7, 7, 0, 360, 3, GoldDark), ShapePath.Arc(0, -0.4f, 7, 7, 0, 360, 2.2f, Gold),
                ShapePath.Arc(0, 0, 7, 7, 211, 254, 1.2f, GoldLight),
            }),
            // White, so the screen tints them; drawn pointing left.
            new PartArt("ui_back", new[] { ShapePath.Line(9, 0, -8, 0, 2.4f, White), ShapePath.Line(-1.2f, -8, -9, 0.8f, 2.4f, White), ShapePath.Line(-1.2f, 8, -9, -0.8f, 2.4f, White) }),
            new PartArt("ui_turn", new[] { ShapePath.Line(1.8f, -3, -2.1f, 0.4f, 1.4f, White), ShapePath.Line(1.8f, 3, -2.1f, -0.4f, 1.4f, White) }),
            new PartArt("ui_disc", new[] { Disc(0, 0, 16, White) }),
            new PartArt("stage_window", new[] { R(-15, -11.5f, 16, 11.5f, Frame), R(-13, -9.5f, 14, 9.5f, Rgba.Hex("#0d1320")), Disc(5, -2.5f, 3.4f, Rgba.Hex("#FFD98A")) }
                .Concat(Enumerable.Range(0, 4).Select(i => R(-9.6f + i * 6.4f, -9.5f, -7.8f + i * 6.4f, 9.5f, Frame)))),
        }.Concat(KitShapes.All()).ToArray();
    }
}
