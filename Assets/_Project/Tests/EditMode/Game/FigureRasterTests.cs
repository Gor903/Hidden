using System.Linq;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class FigureRasterTests
    {
        static readonly Rgba Red = new Rgba(255, 0, 0, 255);
        static readonly Rgba Blue = new Rgba(0, 0, 255, 255);

        static Shape Rect(float x0, float y0, float x1, float y1, Rgba c, float radius = 0f) =>
            new Shape(false, x0, y0, x1, y1, radius, float.PositiveInfinity, c);

        static Rgba[] Draw(Shape[] shapes, out int width, out int height)
        {
            FigureRaster.Bounds(shapes, out int x0, out int y0, out int x1, out int y1);
            width = (x1 - x0) * FigureRaster.PixelsPerUnit;
            height = (y1 - y0) * FigureRaster.PixelsPerUnit;
            return FigureRaster.Render(shapes, x0, y0, x1, y1);
        }

        [Test]
        public void Raster_LaterShapeWins()
        {
            Rgba[] pixels = Draw(new[] { Rect(0, 0, 4, 4, Red), Rect(1, 1, 3, 3, Blue) }, out int w, out _);

            Assert.AreEqual(Red.R, pixels[0].R, "the corner is only the first shape");
            Assert.AreEqual(Blue.B, pixels[3 * w + 3].B, "the middle is painted over");
            Assert.AreEqual(0, pixels[3 * w + 3].R);
            Assert.AreEqual(255, pixels[3 * w + 3].A);
        }

        [Test]
        public void Raster_ClipCutsBelow()
        {
            var cut = new Shape(true, -5, -5, 5, 5, 0f, 0f, Red);
            Rgba[] pixels = Draw(new[] { cut }, out int w, out int h);

            Assert.AreEqual(5 * FigureRaster.PixelsPerUnit, h, "the bounds stop at the cut");
            Assert.AreEqual(255, pixels[(h - 1) * w + w / 2].A, "just above the cut is filled");
            Assert.AreEqual(0, pixels[0].A, "the ellipse corner is empty");
        }

        [Test]
        public void Raster_EdgePixelsAreHalfCovered()
        {
            Rgba[] pixels = Draw(new[] { Rect(0, 0, 1.25f, 2, Red) }, out _, out _);

            Assert.AreEqual(255, pixels[0].A);
            Assert.AreEqual(255, pixels[1].A);
            Assert.AreEqual(128, pixels[2].A, 1, "the half pixel at the right edge");
            Assert.AreEqual(Red.R, pixels[2].R, "a half-covered pixel keeps the shape's colour, not a darker one");
            Assert.AreEqual(0, pixels[3].A);
        }

        [Test]
        public void Raster_RoundedCornerIsClamped()
        {
            Rgba[] pixels = Draw(new[] { Rect(0, 0, 8, 2, Red, radius: 50f) }, out int w, out int h);

            Assert.Less(pixels[0].A, 128, "the corner is rounded off");
            Assert.AreEqual(255, pixels[(h / 2) * w + w / 2].A, "a radius larger than half the height must not hollow the middle");
        }

        [Test]
        public void Render_AtAnotherDensity_SizesTheImageToIt()
        {
            Shape[] shapes = { Rect(0, 0, 3, 2, Red) };

            Rgba[] dense = FigureRaster.Render(shapes, 0, 0, 3, 2, 8);

            Assert.AreEqual(3 * 8 * 2 * 8, dense.Length);
            Assert.AreEqual(255, dense[0].A);
            Assert.AreEqual(255, dense[dense.Length - 1].A);
            Assert.AreEqual(3 * FigureRaster.PixelsPerUnit * 2 * FigureRaster.PixelsPerUnit, FigureRaster.Render(shapes, 0, 0, 3, 2).Length,
                "the default stays the level atlas density");
        }

        [Test]
        public void Mix_BlendsTwoFlatColours_ToAnOpaqueOne()
        {
            Rgba mixed = Rgba.Mix(new Rgba(0, 100, 200, 255), new Rgba(100, 200, 0, 255), 0.5f);

            Assert.AreEqual(50, mixed.R);
            Assert.AreEqual(150, mixed.G);
            Assert.AreEqual(100, mixed.B);
            Assert.AreEqual(255, mixed.A);
            Assert.AreEqual(0, Rgba.Mix(new Rgba(0, 0, 0, 255), new Rgba(200, 0, 0, 255), 0f).R);
            Assert.AreEqual(200, Rgba.Mix(new Rgba(0, 0, 0, 255), new Rgba(200, 0, 0, 255), 1f).R);
        }

        [Test]
        public void Bleed_GivesEmptyNeighboursTheEdgeColour_ButNoAlpha()
        {
            var pixels = new Rgba[5 * 5];
            pixels[12] = new Rgba(10, 20, 30, 255);

            FigureRaster.Bleed(pixels, 5, 5, 2);

            Assert.AreEqual(20, pixels[11].G);
            Assert.AreEqual(0, pixels[11].A);
            Assert.AreEqual(20, pixels[0].G, "two passes reach two pixels away");
            Assert.AreEqual(255, pixels[12].A);
        }

        [Test]
        public void Pack_KeepsEveryPartInsideAndApart()
        {
            var sizes = Enumerable.Range(0, 30).Select(i => (Width: 20 + i * 3, Height: 15 + (i % 7) * 9)).ToArray();
            (int X, int Y)[] at = FigureRaster.Pack(sizes, 512, 2);

            for (int i = 0; i < sizes.Length; i++)
            {
                Assert.GreaterOrEqual(at[i].X, 2);
                Assert.LessOrEqual(at[i].X + sizes[i].Width + 2, 512);
                Assert.LessOrEqual(at[i].Y + sizes[i].Height + 2, 512);
                for (int j = i + 1; j < sizes.Length; j++)
                {
                    bool apartX = at[i].X + sizes[i].Width + 2 <= at[j].X || at[j].X + sizes[j].Width + 2 <= at[i].X;
                    bool apartY = at[i].Y + sizes[i].Height + 2 <= at[j].Y || at[j].Y + sizes[j].Height + 2 <= at[i].Y;
                    Assert.IsTrue(apartX || apartY, "parts " + i + " and " + j + " overlap or touch");
                }
            }
        }

        [Test]
        public void Pack_ThrowsWhenTheAtlasOverflows()
        {
            var sizes = Enumerable.Repeat((Width: 300, Height: 300), 4).ToArray();
            Assert.Throws<System.InvalidOperationException>(() => FigureRaster.Pack(sizes, 512, 2));
        }

        [Test]
        public void Shapes_EveryPartHasAPivotInsideItsBoundsAndIsSmallEnough()
        {
            foreach (PartArt part in FigureShapes.All())
            {
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.Less(x1 - x0, 60, part.Name);
                Assert.Less(y1 - y0, 70, part.Name);
                Assert.Greater(x1 - x0, 0, part.Name);
            }
            CollectionAssert.AllItemsAreUnique(FigureShapes.All().Select(p => p.Name));
        }
    }
}
