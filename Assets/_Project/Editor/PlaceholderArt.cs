using System;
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

        const int SpriteSize = 64;
        const float SpritePixelsPerUnit = 64f;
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
