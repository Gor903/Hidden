using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Editor
{
    public readonly struct Rgba
    {
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;
        public readonly byte A;

        public Rgba(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static Rgba Hex(string rrggbb) => new Rgba(
            Convert.ToByte(rrggbb.Substring(1, 2), 16), Convert.ToByte(rrggbb.Substring(3, 2), 16), Convert.ToByte(rrggbb.Substring(5, 2), 16), 255);

        // A see-through layer over a flat colour is just another flat colour, so no shape needs alpha.
        public static Rgba Mix(Rgba under, Rgba over, float amount) => new Rgba(
            Mix(under.R, over.R, amount), Mix(under.G, over.G, amount), Mix(under.B, over.B, amount), 255);

        static byte Mix(byte a, byte b, float t) => (byte)Math.Round(a + (b - a) * t);
    }

    // A filled rounded rectangle, ellipse or polygon in art units, y down; an ellipse can be cut off below MaxY, and a mask limits any shape to the inside of another.
    public readonly struct Shape
    {
        public readonly bool Ellipse;
        public readonly float X0;
        public readonly float Y0;
        public readonly float X1;
        public readonly float Y1;
        public readonly float Radius;
        public readonly float MaxY;
        public readonly Rgba Color;
        readonly float[] points;
        readonly Shape[] mask;

        public Shape(bool ellipse, float x0, float y0, float x1, float y1, float radius, float maxY, Rgba color)
        {
            Ellipse = ellipse;
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            Radius = radius;
            MaxY = maxY;
            Color = color;
            points = null;
            mask = null;
        }

        Shape(in Shape from, float[] points, Shape[] mask)
        {
            this = from;
            this.points = points;
            this.mask = mask;
        }

        // Corners as x, y pairs; the even-odd rule decides what is inside.
        public static Shape Polygon(Rgba color, float[] points)
        {
            float x0 = points[0];
            float y0 = points[1];
            float x1 = x0;
            float y1 = y0;
            for (int i = 2; i < points.Length; i += 2)
            {
                x0 = Math.Min(x0, points[i]);
                x1 = Math.Max(x1, points[i]);
                y0 = Math.Min(y0, points[i + 1]);
                y1 = Math.Max(y1, points[i + 1]);
            }
            return new Shape(new Shape(false, x0, y0, x1, y1, 0f, float.PositiveInfinity, color), points, null);
        }

        public Shape Inside(Shape outline) => new Shape(this, points, new[] { outline });

        public float VisibleY1 => Math.Min(Y1, MaxY);

        public bool Contains(float x, float y)
        {
            if (y >= MaxY) return false;
            if (mask != null && !mask[0].Contains(x, y)) return false;
            if (Ellipse)
            {
                float rx = (X1 - X0) * 0.5f;
                float ry = (Y1 - Y0) * 0.5f;
                float dx = (x - (X0 + rx)) / rx;
                float dy = (y - (Y0 + ry)) / ry;
                return dx * dx + dy * dy <= 1f;
            }
            if (x < X0 || x > X1 || y < Y0 || y > Y1) return false;
            if (points != null) return InPolygon(x, y);
            float r = Math.Min(Radius, Math.Min(X1 - X0, Y1 - Y0) * 0.5f);
            if (r <= 0f) return true;
            float cx = x < X0 + r ? X0 + r : x > X1 - r ? X1 - r : x;
            float cy = y < Y0 + r ? Y0 + r : y > Y1 - r ? Y1 - r : y;
            return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
        }

        bool InPolygon(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 2; i < points.Length; j = i, i += 2)
            {
                float yi = points[i + 1];
                float yj = points[j + 1];
                if (yi > y != yj > y && x < (points[j] - points[i]) * (y - yi) / (yj - yi) + points[i]) inside = !inside;
            }
            return inside;
        }
    }

    // A software rasteriser: the figures are drawn from shape tables so no external tool or hand-drawn art is needed.
    public static class FigureRaster
    {
        public const int PixelsPerUnit = 2;
        public const int SamplesPerAxis = 4;

        public static void Bounds(IReadOnlyList<Shape> shapes, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = (int)Math.Floor(shapes.Min(s => s.X0));
            y0 = (int)Math.Floor(shapes.Min(s => s.Y0));
            x1 = (int)Math.Ceiling(shapes.Max(s => s.X1));
            y1 = (int)Math.Ceiling(shapes.Max(s => s.VisibleY1));
        }

        // Row 0 is the top. Each pixel averages its samples, and the last shape holding a sample decides that sample's colour.
        public static Rgba[] Render(IReadOnlyList<Shape> shapes, int x0, int y0, int x1, int y1, int pixelsPerUnit = PixelsPerUnit)
        {
            int width = (x1 - x0) * pixelsPerUnit;
            int height = (y1 - y0) * pixelsPerUnit;
            var pixels = new Rgba[width * height];
            float step = 1f / (pixelsPerUnit * SamplesPerAxis);
            for (int py = 0; py < height; py++)
            {
                for (int px = 0; px < width; px++)
                {
                    int covered = 0;
                    int r = 0;
                    int g = 0;
                    int b = 0;
                    for (int sy = 0; sy < SamplesPerAxis; sy++)
                    {
                        float y = y0 + (py * SamplesPerAxis + sy + 0.5f) * step;
                        for (int sx = 0; sx < SamplesPerAxis; sx++)
                        {
                            float x = x0 + (px * SamplesPerAxis + sx + 0.5f) * step;
                            for (int i = shapes.Count - 1; i >= 0; i--)
                            {
                                if (!shapes[i].Contains(x, y)) continue;
                                covered++;
                                r += shapes[i].Color.R;
                                g += shapes[i].Color.G;
                                b += shapes[i].Color.B;
                                break;
                            }
                        }
                    }
                    if (covered == 0) continue;
                    int samples = SamplesPerAxis * SamplesPerAxis;
                    pixels[py * width + px] = new Rgba((byte)(r / covered), (byte)(g / covered), (byte)(b / covered),
                        (byte)Math.Round(255.0 * covered / samples));
                }
            }
            return pixels;
        }

        // Empty pixels take their neighbours' colour so bilinear filtering at a sprite's edge does not pull in black.
        public static void Bleed(Rgba[] pixels, int width, int height, int passes)
        {
            for (int pass = 0; pass < passes; pass++)
            {
                var before = (Rgba[])pixels.Clone();
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (HasColour(before[y * width + x])) continue;
                        int n = 0;
                        int r = 0;
                        int g = 0;
                        int b = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                                Rgba c = before[ny * width + nx];
                                if (!HasColour(c)) continue;
                                n++;
                                r += c.R;
                                g += c.G;
                                b += c.B;
                            }
                        }
                        if (n > 0) pixels[y * width + x] = new Rgba((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                    }
                }
            }
        }

        // A bled pixel has colour but no alpha, so a later pass can spread it one pixel further.
        static bool HasColour(Rgba c) => c.A != 0 || (c.R | c.G | c.B) != 0;

        // Fills rows left to right, tallest parts first, with a gap around each; an atlas that is too small is an error.
        public static (int X, int Y)[] Pack(IReadOnlyList<(int Width, int Height)> sizes, int atlas, int gap)
        {
            var order = Enumerable.Range(0, sizes.Count).OrderByDescending(i => sizes[i].Height).ThenBy(i => i).ToArray();
            var at = new (int X, int Y)[sizes.Count];
            int x = gap;
            int y = gap;
            int rowHeight = 0;
            foreach (int i in order)
            {
                if (x + sizes[i].Width + gap > atlas)
                {
                    x = gap;
                    y += rowHeight + gap;
                    rowHeight = 0;
                }
                if (y + sizes[i].Height + gap > atlas || sizes[i].Width + 2 * gap > atlas)
                    throw new InvalidOperationException("The figure parts do not fit a " + atlas + "x" + atlas + " atlas.");
                at[i] = (x, y);
                x += sizes[i].Width + gap;
                rowHeight = Math.Max(rowHeight, sizes[i].Height);
            }
            return at;
        }
    }
}
