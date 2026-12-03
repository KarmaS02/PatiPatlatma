using UnityEngine;

namespace PatiPatlatma.Arena.Art
{
    /// <summary>
    /// Kare piksel tuvali (referans: pixel.js grid). Koordinatlar referanstaki gibi y aşağı; doku üretirken çevrilir.
    /// Boş piksel alfa 0. Yuvarlama JS Math.round ile aynıdır.
    /// </summary>
    public sealed class PixelGrid
    {
        public readonly int N;
        public readonly Color32[] A;

        public PixelGrid(int n) { N = n; A = new Color32[n * n]; }

        private static int Rd(float v) => Mathf.FloorToInt(v + 0.5f);

        public static bool Empty(Color32 c) => c.a == 0;

        public static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        public static Color32 Hex(string h)
        {
            h = h.TrimStart('#');
            byte P(int i) => (byte)System.Convert.ToInt32(h.Substring(i, 2), 16);
            return new Color32(P(0), P(2), P(4), 255);
        }

        public static Color32 Mix(Color32 a, Color32 b, float t) => new(
            (byte)Rd(a.r + (b.r - a.r) * t), (byte)Rd(a.g + (b.g - a.g) * t), (byte)Rd(a.b + (b.b - a.b) * t), 255);

        public static Color32 Mix(string a, string b, float t) => Mix(Hex(a), Hex(b), t);

        public void Set(float fx, float fy, Color32 c)
        {
            int x = Rd(fx), y = Rd(fy);
            if (x >= 0 && y >= 0 && x < N && y < N) A[y * N + x] = c;
        }

        public void Set(float x, float y, string c) => Set(x, y, Hex(c));

        public Color32 Get(int x, int y) => x < 0 || y < 0 || x >= N || y >= N ? default : A[y * N + x];

        /// <summary>Yalnızca dolu pikseli boyar.</summary>
        public void Paint(float fx, float fy, Color32 c)
        {
            int x = Rd(fx), y = Rd(fy);
            if (!Empty(Get(x, y))) A[y * N + x] = c;
        }

        public void Paint(float x, float y, string c) => Paint(x, y, Hex(c));

        public void Ell(float cx, float cy, float rx, float ry, Color32 c, bool only = false)
        {
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + .5f - cx) / rx, v = (y + .5f - cy) / ry;
                if (u * u + v * v > 1) continue;
                if (only) Paint(x, y, c);
                else Set(x, y, c);
            }
        }

        public void Ell(float cx, float cy, float rx, float ry, string c, bool only = false) => Ell(cx, cy, rx, ry, Hex(c), only);

        public void Rect(int x0, int y0, int w, int h, Color32 c)
        {
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                Set(x, y, c);
        }

        public void Rect(int x0, int y0, int w, int h, string c) => Rect(x0, y0, w, h, Hex(c));

        /// <summary>Satır deseni: her karakter haritadaki renge çevrilir, '.' boş.</summary>
        public void Rows(int x0, int y0, string[] rows, System.Collections.Generic.Dictionary<char, string> map)
        {
            for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
            {
                char ch = rows[j][i];
                if (ch != '.' && map.TryGetValue(ch, out var col)) Set(x0 + i, y0 + j, col);
            }
        }

        /// <summary>Dolu piksele komşu boş pikselleri kontur rengine boyar.</summary>
        public void Outline(Color32 col)
        {
            var b = (Color32[])A.Clone();
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                if (!Empty(b[y * N + x])) continue;
                if (Filled(b, x + 1, y) || Filled(b, x - 1, y) || Filled(b, x, y + 1) || Filled(b, x, y - 1)) A[y * N + x] = col;
            }
        }

        public void Outline(string col) => Outline(Hex(col));

        private bool Filled(Color32[] b, int x, int y) => x >= 0 && y >= 0 && x < N && y < N && !Empty(b[y * N + x]);

        /// <summary>90° saat yönünde q kez döndürülmüş kopya (canvas rotate ile aynı).</summary>
        public PixelGrid Rotated(int q)
        {
            var g = this;
            for (int k = 0; k < (q % 4 + 4) % 4; k++)
            {
                var r = new PixelGrid(N);
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    r.A[x * N + (N - 1 - y)] = g.A[y * N + x];
                g = r;
            }
            return g;
        }

        public PixelGrid Flipped()
        {
            var r = new PixelGrid(N);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                r.A[y * N + (N - 1 - x)] = A[y * N + x];
            return r;
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "PatiArenaPixel",
            };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[(N - 1 - y) * N + x] = A[y * N + x];
            t.SetPixels32(px);
            t.Apply(false, false); // okunabilir kalsın: oda ön izlemesi pikselleri okur
            return t;
        }

        /// <summary>Sol üst pivotlu sprite; 16 piksel = 1 birim.</summary>
        public Sprite ToSprite() =>
            Sprite.Create(ToTexture(), new Rect(0, 0, N, N), new Vector2(0, 1), PatiPatlatma.Core.GameConstants.PixelsPerUnit, 0, SpriteMeshType.FullRect);
    }
}
