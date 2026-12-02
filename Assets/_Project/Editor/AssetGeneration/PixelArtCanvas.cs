using System;
using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Piksel çizim yüzeyi. Koordinatlar sol-üst kökenlidir (x sağa, y aşağı) ki karakter matrisleri
    /// yazıldığı gibi okunsun; Unity'nin sol-alt kökenine dönüşüm yalnızca <see cref="ToTexture"/> içinde yapılır.
    /// </summary>
    public sealed class PixelArtCanvas
    {
        private static readonly Color32 TransparentColor = new(0, 0, 0, 0);
        private readonly Color32[] _pixels;

        public int Width { get; }
        public int Height { get; }

        public PixelArtCanvas(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "Boyut pozitif olmalı.");
            Width = width;
            Height = height;
            _pixels = new Color32[width * height];
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public Color32 GetPixel(int x, int y)
        {
            if (!InBounds(x, y)) throw new ArgumentOutOfRangeException($"({x},{y}) tuval dışında.");
            return _pixels[y * Width + x];
        }

        /// <summary>Tuval dışındaki çizimler sessizce kırpılır (şekil çizerken pratik).</summary>
        public void SetPixel(int x, int y, Color32 color)
        {
            if (InBounds(x, y)) _pixels[y * Width + x] = color;
        }

        public bool IsTransparent(int x, int y) => GetPixel(x, y).a == 0;

        public void Fill(Color32 color)
        {
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = color;
        }

        public void FillRect(int x, int y, int width, int height, Color32 color)
        {
            for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++)
                SetPixel(px, py, color);
        }

        public void DrawRect(int x, int y, int width, int height, Color32 color)
        {
            for (int px = x; px < x + width; px++)
            {
                SetPixel(px, y, color);
                SetPixel(px, y + height - 1, color);
            }

            for (int py = y; py < y + height; py++)
            {
                SetPixel(x, py, color);
                SetPixel(x + width - 1, py, color);
            }
        }

        public void FillCircle(float cx, float cy, float radius, Color32 color)
        {
            float r2 = radius * radius;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r2) SetPixel(x, y, color);
            }
        }

        /// <summary>Eksenlere hizalı elips (merkez ve yarıçaplar piksel cinsinden).</summary>
        public void FillEllipse(float cx, float cy, float rx, float ry, Color32 color)
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) SetPixel(x, y, color);
            }
        }

        /// <summary>Bresenham çizgisi (uçlar dahil).</summary>
        public void DrawLine(int x0, int y0, int x1, int y1, Color32 color)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                SetPixel(x0, y0, color);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        /// <summary>Yalnızca opak piksellerin rengini değiştirir (ör. bir şeklin içine desen çizmek için).</summary>
        public void SetPixelIfOpaque(int x, int y, Color32 color)
        {
            if (InBounds(x, y) && !IsTransparent(x, y)) SetPixel(x, y, color);
        }

        /// <summary>
        /// Karakter matrisini (satır = y) palete göre çizer. '.' saydamdır ve alttaki pikseli değiştirmez.
        /// </summary>
        public void DrawMatrix(IReadOnlyList<string> rows, CatPalette palette, int offsetX = 0, int offsetY = 0)
        {
            if (rows == null) throw new ArgumentNullException(nameof(rows));
            if (palette == null) throw new ArgumentNullException(nameof(palette));

            for (int y = 0; y < rows.Count; y++)
            {
                string row = rows[y];
                for (int x = 0; x < row.Length; x++)
                {
                    char key = row[x];
                    if (key == CatPalette.Transparent) continue;
                    if (!palette.TryGet(key, out var color))
                        throw new ArgumentException($"Satır {y}, sütun {x}: palette'te '{key}' yok.");
                    SetPixel(x + offsetX, y + offsetY, color);
                }
            }
        }

        /// <summary>Opak piksellere 4-komşulukta dokunan saydam piksellere kontur çizer.</summary>
        public void Outline(Color32 color)
        {
            var targets = new List<Vector2Int>();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (!IsTransparent(x, y)) continue;
                if (IsOpaque(x + 1, y) || IsOpaque(x - 1, y) || IsOpaque(x, y + 1) || IsOpaque(x, y - 1))
                    targets.Add(new Vector2Int(x, y));
            }

            foreach (var p in targets) SetPixel(p.x, p.y, color);
        }

        /// <summary>Sol yarıyı sağ yarıya ayna olarak kopyalar (simetrik nesneler için).</summary>
        public void MirrorLeftToRight()
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width / 2; x++)
                _pixels[y * Width + (Width - 1 - x)] = _pixels[y * Width + x];
        }

        public void Blit(PixelArtCanvas source, int destX, int destY)
        {
            for (int y = 0; y < source.Height; y++)
            for (int x = 0; x < source.Width; x++)
            {
                var c = source.GetPixel(x, y);
                if (c.a > 0) SetPixel(destX + x, destY + y, c);
            }
        }

        public void Clear() => Fill(TransparentColor);

        /// <summary>Unity dokusuna dönüştürür (y ekseni ters çevrilir).</summary>
        public Texture2D ToTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            var flipped = new Color32[_pixels.Length];
            for (int y = 0; y < Height; y++)
                Array.Copy(_pixels, y * Width, flipped, (Height - 1 - y) * Width, Width);

            tex.SetPixels32(flipped);
            tex.Apply(false, false);
            return tex;
        }

        private bool IsOpaque(int x, int y) => InBounds(x, y) && GetPixel(x, y).a > 0;
    }
}
