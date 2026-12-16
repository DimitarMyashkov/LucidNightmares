using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LucidNightmares.EditorTools
{
    /// <summary>
    /// Draws stand-in pixel art. A picture is only created when its file is missing,
    /// so real art saved under the same name is never overwritten.
    /// </summary>
    public static class PlaceholderArt
    {
        public const string Folder = "Assets/_Game/Art/Placeholders";

        private static readonly Color Ink = new Color32(18, 14, 28, 255);
        private static readonly Color Pale = new Color32(214, 206, 232, 255);

        /// <summary>A mirrored blob with two eyes, different for every name.</summary>
        public static Sprite CardArt(string name, Color background) => Make($"card_{name}", 128, 128, 64, (pixels, w, h) =>
        {
            var random = new System.Random(StableHash(name));
            Fill(pixels, w, 0, 0, w, h, background * 0.55f);
            var body = Color.Lerp(background, Pale, 0.55f);
            const int cell = 8;
            for (var y = 2; y < 13; y++)
            for (var x = 3; x < 8; x++)
            {
                if (random.NextDouble() > 0.35 + x * 0.08) continue;
                Fill(pixels, w, x * cell, y * cell, cell, cell, body);
                Fill(pixels, w, (15 - x) * cell, y * cell, cell, cell, body);
            }
            Fill(pixels, w, 48, 72, 32, 24, body);
            Fill(pixels, w, 52, 80, 8, 8, Ink);
            Fill(pixels, w, 68, 80, 8, 8, Ink);
        });

        public static Sprite CardBack() => Make("card_back", 128, 128, 64, (pixels, w, h) =>
        {
            Fill(pixels, w, 0, 0, w, h, new Color32(46, 24, 62, 255));
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                if ((x + y) % 24 < 3 || (x - y + 240) % 24 < 3) pixels[y * w + x] = new Color32(98, 62, 120, 255);
            Fill(pixels, w, 48, 48, 32, 32, Ink);
            Fill(pixels, w, 56, 56, 16, 16, Pale);
        });

        public static Sprite Character(string name, Color coat) => Make($"char_{name}", 32, 48, 32, (pixels, w, h) =>
        {
            var skin = new Color32(232, 200, 180, 255);
            Fill(pixels, w, 9, 0, 5, 12, Ink);
            Fill(pixels, w, 18, 0, 5, 12, Ink);
            Fill(pixels, w, 7, 12, 18, 18, coat);
            Fill(pixels, w, 4, 14, 3, 13, coat);
            Fill(pixels, w, 25, 14, 3, 13, coat);
            Fill(pixels, w, 8, 30, 16, 14, skin);
            Fill(pixels, w, 7, 40, 18, 6, Ink);
            Fill(pixels, w, 11, 35, 3, 3, Ink);
            Fill(pixels, w, 18, 35, 3, 3, Ink);
        });

        public static Sprite Portrait(string name, Color coat) => Make($"portrait_{name}", 256, 256, 128, (pixels, w, h) =>
        {
            var skin = new Color32(232, 200, 180, 255);
            Fill(pixels, w, 40, 0, 176, 88, coat);
            Fill(pixels, w, 72, 72, 112, 128, skin);
            Fill(pixels, w, 64, 176, 128, 48, Ink);
            Fill(pixels, w, 96, 136, 16, 16, Ink);
            Fill(pixels, w, 144, 136, 16, 16, Ink);
            Fill(pixels, w, 112, 96, 32, 8, Ink);
        });

        public static Sprite Tile(string name, Color baseColor, Color line) => Make($"tile_{name}", 32, 32, 32, (pixels, w, h) =>
        {
            Fill(pixels, w, 0, 0, w, h, baseColor);
            Fill(pixels, w, 0, 0, w, 1, line);
            Fill(pixels, w, 0, 0, 1, h, line);
            var random = new System.Random(StableHash(name));
            for (var i = 0; i < 24; i++)
                pixels[random.Next(h) * w + random.Next(w)] = Color.Lerp(baseColor, line, 0.6f);
        });

        public static Sprite Block(string name, int width, int height, Color fill, Color edge) =>
            Make($"prop_{name}", width, height, 32, (pixels, w, h) =>
            {
                Fill(pixels, w, 0, 0, w, h, edge);
                Fill(pixels, w, 2, 2, w - 4, h - 4, fill);
                Fill(pixels, w, 4, h * 2 / 3, w - 8, 2, edge);
            });

        private static int StableHash(string text)
        {
            unchecked
            {
                var hash = 23;
                foreach (var c in text) hash = hash * 31 + c;
                return hash;
            }
        }

        private static void Fill(Color[] pixels, int stride, int x, int y, int width, int height, Color color)
        {
            color.a = 1f;
            for (var row = y; row < y + height; row++)
            for (var column = x; column < x + width; column++)
                pixels[row * stride + column] = color;
        }

        private static Sprite Make(string name, int width, int height, int pixelsPerUnit, Action<Color[], int, int> draw)
        {
            var path = $"{Folder}/{name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Folder);
                var pixels = new Color[width * height];
                draw(pixels, width, height);
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
