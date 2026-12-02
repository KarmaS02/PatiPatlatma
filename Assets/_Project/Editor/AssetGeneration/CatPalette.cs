using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Tüm pixel art'ın paylaştığı sınırlı kedi paleti. Karakter matrislerindeki her harf bir renge eşlenir.
    /// '.' her zaman saydamdır. Yeni renk eklemek görsel tutarlılığı bozacağı için bilinçli olarak sınırlıdır.
    /// </summary>
    public sealed class CatPalette
    {
        public const char Transparent = '.';

        public static CatPalette Default { get; } = new(new Dictionary<char, Color32>
        {
            ['k'] = Hex(0x2B, 0x1D, 0x1A), // kontur (koyu kahve)
            ['o'] = Hex(0xF2, 0x91, 0x3D), // turuncu tekir
            ['O'] = Hex(0xC4, 0x62, 0x2D), // tekir çizgisi
            ['c'] = Hex(0xFC, 0xE8, 0xC8), // krem
            ['w'] = Hex(0xFF, 0xFF, 0xFF), // beyaz
            ['p'] = Hex(0xF4, 0xA6, 0xB5), // pembe (burun, kulak içi)
            ['g'] = Hex(0x6D, 0xBE, 0x45), // yeşil (göz, kedi otu)
            ['b'] = Hex(0x7F, 0xC4, 0xF0), // açık mavi (buz)
            ['B'] = Hex(0x2F, 0x5D, 0x9E), // koyu mavi
            ['r'] = Hex(0xE0, 0x46, 0x4E), // kırmızı (yün, lazer)
            ['R'] = Hex(0x9C, 0x2A, 0x3A), // koyu kırmızı
            ['y'] = Hex(0xF7, 0xD1, 0x54), // sarı (çıngırak)
            ['n'] = Hex(0x8A, 0x5A, 0x3B), // ahşap / karton
            ['N'] = Hex(0x5C, 0x3A, 0x26), // koyu ahşap
            ['s'] = Hex(0xA8, 0xAE, 0xB4), // gri (robot süpürge)
            ['S'] = Hex(0x5B, 0x61, 0x69), // koyu gri
            ['m'] = Hex(0x8E, 0x6B, 0xBF), // mor (rakip kedi)
            ['l'] = Hex(0xE9, 0xD7, 0xB7), // halı açık
            ['L'] = Hex(0xD2, 0xBA, 0x93), // halı koyu
        });

        private readonly Dictionary<char, Color32> _colors;

        public CatPalette(IDictionary<char, Color32> colors)
        {
            _colors = new Dictionary<char, Color32>(colors);
        }

        public IReadOnlyCollection<char> Keys => _colors.Keys;

        public bool Contains(char key) => key == Transparent || _colors.ContainsKey(key);

        public bool TryGet(char key, out Color32 color)
        {
            if (key == Transparent)
            {
                color = new Color32(0, 0, 0, 0);
                return true;
            }

            return _colors.TryGetValue(key, out color);
        }

        public Color32 this[char key] =>
            TryGet(key, out var c) ? c : throw new KeyNotFoundException($"Palette'te '{key}' rengi yok.");

        /// <summary>Bazı renkleri değiştirilmiş kopya (palet takası: ör. mor rakip kedi).</summary>
        public CatPalette With(params (char Key, Color32 Color)[] overrides)
        {
            var colors = new Dictionary<char, Color32>(_colors);
            foreach (var (key, color) in overrides) colors[key] = color;
            return new CatPalette(colors);
        }

        public static Color32 Hex(byte r, byte g, byte b) => new(r, g, b, 255);
    }
}
