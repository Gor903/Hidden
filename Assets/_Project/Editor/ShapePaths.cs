using System;
using System.Collections.Generic;

namespace Hidden.Editor
{
    // Outlines the raster has no shape for, flattened to polygons: curves, thick lines and arcs. Coordinates are art units, y down.
    public sealed class ShapePath
    {
        const int CurveSteps = 12;
        const float ArcStepDegrees = 10f;

        readonly List<float> points = new List<float>();

        public ShapePath(float x, float y) => Add(x, y);

        public ShapePath To(float x, float y)
        {
            Add(x, y);
            return this;
        }

        public ShapePath Quad(float cx, float cy, float x, float y)
        {
            float x0 = points[points.Count - 2];
            float y0 = points[points.Count - 1];
            for (int i = 1; i <= CurveSteps; i++)
            {
                float t = (float)i / CurveSteps;
                float u = 1f - t;
                Add(u * u * x0 + 2f * u * t * cx + t * t * x, u * u * y0 + 2f * u * t * cy + t * t * y);
            }
            return this;
        }

        public ShapePath Cubic(float ax, float ay, float bx, float by, float x, float y)
        {
            float x0 = points[points.Count - 2];
            float y0 = points[points.Count - 1];
            for (int i = 1; i <= CurveSteps; i++)
            {
                float t = (float)i / CurveSteps;
                float u = 1f - t;
                Add(u * u * u * x0 + 3f * u * u * t * ax + 3f * u * t * t * bx + t * t * t * x,
                    u * u * u * y0 + 3f * u * u * t * ay + 3f * u * t * t * by + t * t * t * y);
            }
            return this;
        }

        public Shape Fill(Rgba color) => Shape.Polygon(color, points.ToArray());

        public static Shape Line(float x0, float y0, float x1, float y1, float width, Rgba color)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float half = width * 0.5f / (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = -dy * half;
            float ny = dx * half;
            return new ShapePath(x0 + nx, y0 + ny).To(x1 + nx, y1 + ny).To(x1 - nx, y1 - ny).To(x0 - nx, y0 - ny).Fill(color);
        }

        // Degrees run clockwise from the right, as y points down; 0 to 180 is the lower half.
        public static Shape Arc(float cx, float cy, float rx, float ry, float from, float to, float width, Rgba color)
        {
            int steps = (int)Math.Ceiling((to - from) / ArcStepDegrees);
            float half = width * 0.5f;
            var path = new ShapePath(cx + (rx + half) * Cos(from), cy + (ry + half) * Sin(from));
            for (int i = 1; i <= steps; i++)
            {
                float a = from + (to - from) * i / steps;
                path.Add(cx + (rx + half) * Cos(a), cy + (ry + half) * Sin(a));
            }
            for (int i = steps; i >= 0; i--)
            {
                float a = from + (to - from) * i / steps;
                path.Add(cx + (rx - half) * Cos(a), cy + (ry - half) * Sin(a));
            }
            return path.Fill(color);
        }

        void Add(float x, float y)
        {
            points.Add(x);
            points.Add(y);
        }

        static float Cos(float degrees) => (float)Math.Cos(degrees * Math.PI / 180.0);

        static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180.0);
    }
}
