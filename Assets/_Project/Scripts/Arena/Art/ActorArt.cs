using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.Art
{
    /// <summary>
    /// Referansta tuvale doğrudan çizilen küçük parçaların sprite karşılıkları: güçlendirme kartı, kalkan halkası,
    /// tek piksel ve oda ön izlemesi. Ölçüler referansın 48 px karosundan 16 px'e (1/3) çevrildi.
    /// </summary>
    public static class ActorArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new();
        private static Sprite _px;

        /// <summary>Sol üst pivotlu 1x1 beyaz piksel (ölçekle dikdörtgen olur).</summary>
        public static Sprite Pixel
        {
            get
            {
                if (_px != null) return _px;
                var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                t.SetPixel(0, 0, Color.white);
                t.Apply();
                _px = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0, 1), 16);
                return _px;
            }
        }

        /// <summary>Kart: mürekkep gölge 12x11, kağıt 10x10 (kötü ise yeşilimsi), kenarlar ve ortada ikon.</summary>
        public static Sprite Card(string icon, bool bad) => Get($"card{icon}{bad}", () =>
        {
            var g = new PixelGrid(16);
            const string ink = "#3a2516";
            g.Rect(2, 3, 12, 11, ink);
            g.Rect(3, 2, 10, 10, bad ? "#d9e2b8" : "#fff4dd");
            g.Rect(2, 2, 1, 10, ink); g.Rect(13, 2, 1, 10, ink); g.Rect(3, 1, 10, 1, ink);
            var ic = IconArt.Grid(icon);
            int ox = Mathf.FloorToInt(8 - ic.N / 2f + .5f), oy = Mathf.FloorToInt(7 - ic.N / 2f + .5f);
            for (int y = 0; y < ic.N; y++)
            for (int x = 0; x < ic.N; x++)
            {
                var c = ic.A[y * ic.N + x];
                if (!PixelGrid.Empty(c)) g.Set(ox + x, oy + y, c);
            }
            return g;
        });

        /// <summary>Kesik çizgili mavi kalkan halkası (yarıçap 9.3x10 piksel), 24x24 tuval, merkez (12,12).</summary>
        public static Sprite ShieldRing() => Get("shield", () =>
        {
            var g = new PixelGrid(24);
            var col = PixelGrid.Hex("#4a8fe0");
            float s = 0, px = 0, py = 0;
            for (int i = 0; i <= 720; i++)
            {
                float a = i / 720f * Mathf.PI * 2;
                float x = 12 + Mathf.Cos(a) * 9.33f, y = 12 + Mathf.Sin(a) * 10f;
                if (i > 0) s += Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                px = x; py = y;
                if (s % 3.33f < 2f) g.Set(x - .5f, y - .5f, col);
            }
            return g;
        });

        /// <summary>Oda ön izlemesi: her karo 3x3 piksele ortalanarak küçültülür (menü kartları için).</summary>
        public static Sprite Preview(ArenaDef a) => GetSprite("prev" + a.Id, () =>
        {
            const int s = 3;
            int w = ArenaConst.W * s, h = ArenaConst.H * s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var th = TileArt.Theme(a.Theme);
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++)
            {
                char ch = a.Layout[r][c];
                var layers = new List<Sprite> { th.Floor[(r * 3 + c) % 2] };
                bool edge = r == 0 || c == 0 || r == ArenaConst.H - 1 || c == ArenaConst.W - 1;
                if (ch == '#') layers.Add(edge ? th.Edge : th.Wall);
                else if (ch == 'w') layers.Add(TileArt.Puddle(0));
                else if (ch == 'A' || ch == 'B') layers.Add(TileArt.Tunnel(ch == 'B'));
                else if (ArenaConst.ConveyorDir(ch, out _)) layers.Add(TileArt.Conveyor(ch, 0));
                else if (ch == '.' && (r * 7 + c * 3) % 5 < 2 && !(r < 3 && c < 3) && !(r > 9 && c > 11) && !(r < 3 && c > 11) && !(r > 9 && c < 3))
                    layers.Add(TileArt.Box(0));
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    var col = Average(layers, x, y, s);
                    if (a.IsDark)
                    {
                        float px = c * s + x, py = r * s + y, d = Mathf.Sqrt((px - 7.5f) * (px - 7.5f) + (py - 7.5f) * (py - 7.5f));
                        float k = Mathf.Clamp01((d - 1.5f) / (20.6f - 1.5f)) * .9f;
                        col = Color.Lerp(col, new Color(10 / 255f, 6 / 255f, 18 / 255f), k);
                    }
                    tex.SetPixel(c * s + x, h - 1 - (r * s + y), col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 16);
        });

        private static Color Average(List<Sprite> layers, int bx, int by, int s)
        {
            int cell = 16 / s; // 5 piksel blok (16/3), son sütun/satır yok sayılır
            Color sum = default;
            int n = 0;
            for (int y = by * cell; y < (by + 1) * cell; y++)
            for (int x = bx * cell; x < (bx + 1) * cell; x++)
            {
                Color c = default;
                foreach (var l in layers)
                {
                    var p = l.texture.GetPixel(x, 15 - y);
                    c = Color.Lerp(c, p, p.a);
                    c.a = Mathf.Max(c.a, p.a);
                }
                sum += c;
                n++;
            }
            var avg = sum / n;
            avg.a = 1;
            return avg;
        }

        private static Sprite Get(string key, System.Func<PixelGrid> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make().ToSprite(); // sahne boşaltımında yok edildiyse yeniden üret
            return s;
        }

        private static Sprite GetSprite(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }
    }
}
