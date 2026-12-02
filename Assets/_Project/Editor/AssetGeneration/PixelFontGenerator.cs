using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Koddan üretilen 5x7 piksel yazı tipi "PatiPixel": glif matrisleri → 128x128 atlas PNG → statik TMP_FontAsset
    /// (Bitmap shader, ölçek 1). Hücre 11 satır: 0-1 aksan, 2 boşluk, 3-9 gövde, 10 kuyruk (Ç Ş ,).
    /// Küçük harfler büyük harf gliflerini paylaşır (i → İ, ı → I). Punto 8 = atlasın 1 pikseli; 16/24 tam katlardır.
    /// </summary>
    public static class PixelFontGenerator
    {
        public const string Folder = "Assets/_Project/Fonts";
        public const string AtlasPath = Folder + "/PatiPixel.png";
        public const string FontPath = Folder + "/PatiPixel.asset";
        public const int PointSize = 8;

        private const int AtlasSize = 128;
        private const int CellHeight = 11;
        private const int SlotWidth = 8;
        private const int SlotHeight = 13;
        private const int Baseline = 10;          // gövdenin son satırının (9) altı
        private const int SpaceAdvance = 4;

        private enum Mark { None, Dot, Dots, Breve, Cedilla, Tail }

        private static readonly Dictionary<char, string[]> Base = new()
        {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { "###", ".#.", ".#.", ".#.", ".#.", ".#.", "###" },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { ".#.", "##.", ".#.", ".#.", ".#.", ".#.", "###" },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." },
            ['.'] = new[] { ".", ".", ".", ".", ".", ".", "#" },
            [':'] = new[] { ".", ".", "#", ".", ".", "#", "." },
            ['!'] = new[] { "#", "#", "#", "#", "#", ".", "#" },
            ['?'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
            ['-'] = new[] { "...", "...", "...", "###", "...", "...", "..." },
            ['+'] = new[] { "...", "...", ".#.", "###", ".#.", "...", "..." },
            ['='] = new[] { "...", "...", "###", "...", "###", "...", "..." },
            ['/'] = new[] { "....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...." },
            ['\''] = new[] { "#", "#", ".", ".", ".", ".", "." },
            ['('] = new[] { ".#", "#.", "#.", "#.", "#.", "#.", ".#" },
            [')'] = new[] { "#.", ".#", ".#", ".#", ".#", ".#", "#." },
            ['%'] = new[] { "##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##" },
            ['*'] = new[] { "...", "#.#", ".#.", "#.#", "...", "...", "..." },
            ['<'] = new[] { "...#", "..#.", ".#..", "#...", ".#..", "..#.", "...#" },
            ['>'] = new[] { "#...", ".#..", "..#.", "...#", "..#.", ".#..", "#..." },
        };

        /// <summary>Türkçe harfler ve virgül: temel glif + işaret.</summary>
        private static readonly Dictionary<char, (char Base, Mark Mark)> Composites = new()
        {
            ['Ç'] = ('C', Mark.Cedilla),
            ['Ş'] = ('S', Mark.Cedilla),
            ['Ğ'] = ('G', Mark.Breve),
            ['İ'] = ('I', Mark.Dot),
            ['Ö'] = ('O', Mark.Dots),
            ['Ü'] = ('U', Mark.Dots),
            [','] = ('.', Mark.Tail),
        };

        /// <summary>Küçük harf → büyük harf glifi (Türkçe kuralı: i → İ, ı → I).</summary>
        private static char GlyphFor(char lower) => lower switch
        {
            'i' => 'İ',
            'ı' => 'I',
            _ => char.ToUpperInvariant(lower),
        };

        public static IEnumerable<char> SupportedCharacters
        {
            get
            {
                foreach (var c in Base.Keys) yield return c;
                foreach (var c in Composites.Keys) yield return c;
            }
        }

        [MenuItem("Tools/Cat Bomber/Generate Pixel Font", priority = 24)]
        public static TMP_FontAsset Generate()
        {
            Directory.CreateDirectory(Folder);
            var glyphs = new List<(char Ch, bool[,] Pixels, int Width)>();
            foreach (var c in SupportedCharacters) glyphs.Add(Render(c));

            var placements = WriteAtlas(glyphs);
            var atlas = ImportAtlas();
            var font = BuildFontAsset(atlas, glyphs, placements);

            if (TMP_Settings.instance != null)
            {
                TMP_Settings.defaultFontAsset = font;
                EditorUtility.SetDirty(TMP_Settings.instance);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetGen] PatiPixel yazı tipi üretildi ({glyphs.Count} glif).");
            return font;
        }

        /// <summary>Glifi 11 satırlık hücreye yerleştirir, boş sütunları kırpar.</summary>
        private static (char, bool[,], int) Render(char c)
        {
            var (baseChar, mark) = Composites.TryGetValue(c, out var comp) ? comp : (c, Mark.None);
            var rows = Base[baseChar];
            int width = rows[0].Length;
            var px = new bool[width, CellHeight];
            for (int r = 0; r < 7; r++)
            for (int x = 0; x < width; x++)
                px[x, r + 3] = rows[r][x] == '#';

            int mid = width / 2;
            switch (mark)
            {
                case Mark.Dot: px[mid, 1] = true; break;
                case Mark.Dots: px[1, 1] = true; px[width - 2, 1] = true; break;
                case Mark.Breve:
                    px[1, 0] = true; px[width - 2, 0] = true;
                    for (int x = 1; x <= width - 2; x++) px[x, 1] = true;
                    break;
                case Mark.Cedilla: px[mid, 10] = true; px[mid - 1, 10] = true; break;
                case Mark.Tail: px[0, 10] = true; break;
            }

            return (c, px, width);
        }

        private static Dictionary<char, RectInt> WriteAtlas(List<(char Ch, bool[,] Pixels, int Width)> glyphs)
        {
            var tex = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false);
            var clear = new Color32[AtlasSize * AtlasSize];
            tex.SetPixels32(clear);

            int perRow = AtlasSize / SlotWidth;
            var rects = new Dictionary<char, RectInt>();
            for (int i = 0; i < glyphs.Count; i++)
            {
                var (ch, px, w) = glyphs[i];
                int gx = (i % perRow) * SlotWidth + 1;
                int gy = AtlasSize - ((i / perRow) + 1) * SlotHeight + 1; // atlas alttan yukarı; satırlar üstten dizilir
                for (int r = 0; r < CellHeight; r++)
                for (int x = 0; x < w; x++)
                    if (px[x, r]) tex.SetPixel(gx + x, gy + (CellHeight - 1 - r), Color.white);
                rects[ch] = new RectInt(gx, gy, w, CellHeight);
            }

            tex.Apply();
            File.WriteAllBytes(AtlasPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return rects;
        }

        private static Texture2D ImportAtlas()
        {
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
        }

        private static TMP_FontAsset BuildFontAsset(Texture2D atlas, List<(char Ch, bool[,] Pixels, int Width)> glyphs, Dictionary<char, RectInt> rects)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            bool isNew = font == null;
            if (isNew)
            {
                font = ScriptableObject.CreateInstance<TMP_FontAsset>();
                font.name = "PatiPixel";
            }

            SetField(font, "m_Version", "1.1.0");
            SetField(font, "m_AtlasWidth", AtlasSize);
            SetField(font, "m_AtlasHeight", AtlasSize);
            SetField(font, "m_AtlasPadding", 1);
            SetField(font, "m_AtlasRenderMode", GlyphRenderMode.RASTER);
            font.atlasPopulationMode = AtlasPopulationMode.Static;

            font.faceInfo = new FaceInfo
            {
                familyName = "PatiPixel",
                styleName = "Regular",
                pointSize = PointSize,
                scale = 1f,
                lineHeight = 13,
                ascentLine = Baseline,
                capLine = 7,
                meanLine = 7,
                baseline = 0,
                descentLine = -1,
                underlineOffset = -1,
                underlineThickness = 1,
                strikethroughOffset = 3,
                strikethroughThickness = 1,
                superscriptOffset = 4,
                superscriptSize = 0.5f,
                subscriptOffset = -1,
                subscriptSize = 0.5f,
                tabWidth = SpaceAdvance * 4,
            };

            font.glyphTable.Clear();
            font.characterTable.Clear();
            uint index = 0;
            var byChar = new Dictionary<char, Glyph>();

            var space = new Glyph(index++, new GlyphMetrics(0, 0, 0, 0, SpaceAdvance), new GlyphRect(0, 0, 0, 0), 1f, 0);
            font.glyphTable.Add(space);
            font.characterTable.Add(new TMP_Character(' ', font, space));
            font.characterTable.Add(new TMP_Character(' ', font, space));

            foreach (var (ch, _, w) in glyphs)
            {
                var r = rects[ch];
                var glyph = new Glyph(index++, new GlyphMetrics(w, CellHeight, 0, Baseline, w + 1), new GlyphRect(r.x, r.y, r.width, r.height), 1f, 0);
                font.glyphTable.Add(glyph);
                font.characterTable.Add(new TMP_Character(ch, font, glyph));
                byChar[ch] = glyph;
            }

            // Küçük harfler: aynı glifi paylaşan karakter kayıtları.
            foreach (char lower in "abcdefghijklmnopqrstuvwxyzçğıöşü")
                if (byChar.TryGetValue(GlyphFor(lower), out var g))
                    font.characterTable.Add(new TMP_Character(lower, font, g));

            font.atlasTextures = new[] { atlas };

            if (isNew) AssetDatabase.CreateAsset(font, FontPath);

            var material = font.material;
            if (material == null)
            {
                material = new Material(Shader.Find("TextMeshPro/Bitmap")) { name = "PatiPixel Material" };
                AssetDatabase.AddObjectToAsset(material, font);
                font.material = material;
            }

            material.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            font.ReadFontAssetDefinition();
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(font);
            return font;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = typeof(TMP_FontAsset).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                        ?? typeof(TMP_FontAsset).BaseType?.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) throw new System.MissingFieldException(nameof(TMP_FontAsset), name);
            field.SetValue(target, value);
        }
    }
}
