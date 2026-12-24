using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Flat generated textures so the project builds and runs before any real art exists.
    public static class PlaceholderArt
    {
        public const string Directory = "Assets/_Project/Art/Generated";
        public const string SquarePath = Directory + "/square.png";
        public const string DiscPath = Directory + "/disc.png";
        public const string HeartPath = Directory + "/heart.png";

        const int SpriteSize = 64;
        const float SpritePixelsPerUnit = 64f;
        const int HeartSamples = 4;
        const int HeartCurveSteps = 24;
        const int IconSize = 1024;
        // Adaptive icon layers are 108 dp; 432 px is 4x, with the visible content kept inside the centre 66 dp.
        const int LayerSize = 432;
        const float IconDiscRadius = 0.3f;
        const float LayerDiscRadius = 0.22f;

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 IconBackground = new Color32(0x1A, 0x1D, 0x2B, 255);
        static readonly Color32 IconDisc = new Color32(0xE8, 0x70, 0x1F, 255);

        public static void Create()
        {
            System.IO.Directory.CreateDirectory(Directory);

            Write(SquarePath, SpriteSize, Fill(SpriteSize, White), sprite: true);
            Write(DiscPath, SpriteSize, Disc(SpriteSize, 0.5f, White, Clear), sprite: true);
            Write(HeartPath, SpriteSize, Heart(SpriteSize), sprite: true);
            Write(ReleaseSettings.IconPath, IconSize, Disc(IconSize, IconDiscRadius, IconDisc, IconBackground), sprite: false);
            Write(ReleaseSettings.AdaptiveForegroundPath, LayerSize, Disc(LayerSize, LayerDiscRadius, IconDisc, Clear), sprite: false);
            Write(ReleaseSettings.AdaptiveBackgroundPath, LayerSize, Fill(LayerSize, IconBackground), sprite: false);

            AssetDatabase.Refresh();
        }

        static Color32[] Fill(int size, Color32 color)
        {
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            return pixels;
        }

        // Radius is a fraction of the width; the edge is one pixel of coverage so the disc is not jagged.
        static Color32[] Disc(int size, float radiusFraction, Color32 inside, Color32 outside)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            float radius = size * radiusFraction;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre));
                    float coverage = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = Color32.Lerp(outside, inside, coverage);
                }
            }
            return pixels;
        }

        // White so the HUD can tint it; the outline is the concept preview's, fitted to the width and centred.
        static Color32[] Heart(int size)
        {
            var outline = new List<Vector2>();
            Curve(outline, new Vector2(0f, 0.9f), new Vector2(-1.5f, -0.1f), new Vector2(-0.95f, -1.05f), new Vector2(-0.45f, -0.85f));
            Curve(outline, new Vector2(-0.45f, -0.85f), new Vector2(-0.1f, -0.75f), new Vector2(0f, -0.35f));
            Curve(outline, new Vector2(0f, -0.35f), new Vector2(0.1f, -0.75f), new Vector2(0.45f, -0.85f));
            Curve(outline, new Vector2(0.45f, -0.85f), new Vector2(0.95f, -1.05f), new Vector2(1.5f, -0.1f), new Vector2(0f, 0.9f));

            Vector2 min = outline[0];
            Vector2 max = outline[0];
            foreach (Vector2 p in outline)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            float scale = (size - 2f) / (max.x - min.x);
            Vector2 middle = (min + max) * 0.5f;

            var pixels = new Color32[size * size];
            float centre = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < HeartSamples; sy++)
                    {
                        for (int sx = 0; sx < HeartSamples; sx++)
                        {
                            float px = (x + (sx + 0.5f) / HeartSamples - centre) / scale + middle.x;
                            // The outline is drawn y down and the texture is y up.
                            float py = middle.y - (y + (sy + 0.5f) / HeartSamples - centre) / scale;
                            if (Contains(outline, new Vector2(px, py))) inside++;
                        }
                    }
                    byte alpha = (byte)Mathf.RoundToInt(255f * inside / (HeartSamples * HeartSamples));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            return pixels;
        }

        static void Curve(List<Vector2> into, Vector2 from, Vector2 control1, Vector2 control2, Vector2 to)
        {
            for (int i = 1; i <= HeartCurveSteps; i++)
            {
                float t = (float)i / HeartCurveSteps;
                float u = 1f - t;
                into.Add(u * u * u * from + 3f * u * u * t * control1 + 3f * u * t * t * control2 + t * t * t * to);
            }
        }

        static void Curve(List<Vector2> into, Vector2 from, Vector2 control, Vector2 to)
        {
            for (int i = 1; i <= HeartCurveSteps; i++)
            {
                float t = (float)i / HeartCurveSteps;
                float u = 1f - t;
                into.Add(u * u * from + 2f * u * t * control + t * t * to);
            }
        }

        static bool Contains(List<Vector2> polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        static void Write(string path, int size, Color32[] pixels, bool sprite)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("No texture importer for " + path);

            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = SpritePixelsPerUnit;
            }
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
