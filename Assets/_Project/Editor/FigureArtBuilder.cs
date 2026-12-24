using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Hidden.Game;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Hidden.Editor
{
    // Draws the figure atlas from FigureShapes and slices it, so no hand-made art or external tool is involved.
    public static class FigureArtBuilder
    {
        public const string TexturePath = PlaceholderArt.Directory + "/figures.png";
        public const string SetPath = PlaceholderArt.Directory + "/figures.asset";
        public const int AtlasSize = 512;

        const int GapPixels = 2;
        const int BleedPasses = 2;

        public static FigureArtSet Create()
        {
            Directory.CreateDirectory(PlaceholderArt.Directory);
            var parts = FigureShapes.All();
            var bounds = new (int X0, int Y0, int X1, int Y1)[parts.Count];
            var sizes = new (int Width, int Height)[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                FigureRaster.Bounds(parts[i].Shapes, out bounds[i].X0, out bounds[i].Y0, out bounds[i].X1, out bounds[i].Y1);
                sizes[i] = ((bounds[i].X1 - bounds[i].X0) * FigureRaster.PixelsPerUnit, (bounds[i].Y1 - bounds[i].Y0) * FigureRaster.PixelsPerUnit);
            }
            (int X, int Y)[] at = FigureRaster.Pack(sizes, AtlasSize, GapPixels);

            var atlas = new Rgba[AtlasSize * AtlasSize];
            for (int i = 0; i < parts.Count; i++)
            {
                Rgba[] pixels = FigureRaster.Render(parts[i].Shapes, bounds[i].X0, bounds[i].Y0, bounds[i].X1, bounds[i].Y1);
                for (int y = 0; y < sizes[i].Height; y++)
                    for (int x = 0; x < sizes[i].Width; x++)
                        atlas[(at[i].Y + y) * AtlasSize + at[i].X + x] = pixels[y * sizes[i].Width + x];
            }
            FigureRaster.Bleed(atlas, AtlasSize, AtlasSize, BleedPasses);

            WriteTexture(atlas);
            ImportAndSlice(parts.Select(p => p.Name).ToArray(), bounds, sizes, at);
            return UpdateSet();
        }

        static void WriteTexture(Rgba[] atlas)
        {
            // Unity's rows run bottom to top; the atlas is laid out top to bottom.
            var colors = new Color32[atlas.Length];
            for (int y = 0; y < AtlasSize; y++)
                for (int x = 0; x < AtlasSize; x++)
                {
                    Rgba c = atlas[y * AtlasSize + x];
                    colors[(AtlasSize - 1 - y) * AtlasSize + x] = new Color32(c.R, c.G, c.B, c.A);
                }

            var texture = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                texture.SetPixels32(colors);
                png = texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            // An identical file is left alone so a second setup run does not touch the working tree.
            if (!File.Exists(TexturePath) || !File.ReadAllBytes(TexturePath).SequenceEqual(png)) File.WriteAllBytes(TexturePath, png);
        }

        static void ImportAndSlice(string[] names, (int X0, int Y0, int X1, int Y1)[] bounds, (int Width, int Height)[] sizes, (int X, int Y)[] at)
        {
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("No texture importer for " + TexturePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = FigureRaster.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            var rects = new SpriteRect[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int width = sizes[i].Width;
                int height = sizes[i].Height;
                // Ids come from the name, so a rebuild keeps every reference to a sprite.
                rects[i] = new SpriteRect
                {
                    name = names[i],
                    spriteID = new GUID(Hash128.Compute(names[i]).ToString()),
                    rect = new Rect(at[i].X, AtlasSize - at[i].Y - height, width, height),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(-bounds[i].X0 / (float)(bounds[i].X1 - bounds[i].X0), bounds[i].Y1 / (float)(bounds[i].Y1 - bounds[i].Y0)),
                };
            }
            provider.SetSpriteRects(rects);
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToArray());
            provider.Apply();
            importer.SaveAndReimport();
        }

        static FigureArtSet UpdateSet()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(TexturePath).OfType<Sprite>().ToDictionary(s => s.name);
            var set = AssetDatabase.LoadAssetAtPath<FigureArtSet>(SetPath);
            bool created = set == null;
            if (created) set = ScriptableObject.CreateInstance<FigureArtSet>();

            Fill(set.prisoner, "prisoner_", sprites);
            Fill(set.officer, "officer_", sprites);
            Fill(set, string.Empty, sprites);

            if (created) AssetDatabase.CreateAsset(set, SetPath);
            else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        static void Fill(object target, string prefix, Dictionary<string, Sprite> sprites)
        {
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(Sprite)) continue;
                if (!sprites.TryGetValue(prefix + field.Name, out Sprite sprite))
                    throw new InvalidOperationException("The atlas has no sprite '" + prefix + field.Name + "'.");
                field.SetValue(target, sprite);
            }
        }
    }
}
