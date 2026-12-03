using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.Art
{
    public sealed class CatDef
    {
        public string Id, Name, Base, Light, Dark, Eye, Pat, Out, Patch;
    }

    /// <summary>12 kedi ve 6 aksesuar, 22x22 piksel, 4 yön x 4 kare (referans: pixel.js cat/accessory birebir).</summary>
    public static class CatArt
    {
        public static readonly CatDef[] Cats =
        {
            new() { Id = "turuncu", Name = "Turuncu", Base = "#ee8a2e", Light = "#fde3c0", Dark = "#b85a17", Eye = "#2a1a0e", Pat = "tabby" },
            new() { Id = "kara", Name = "Kara", Base = "#2e2a36", Light = "#4a4456", Dark = "#1d1a24", Eye = "#f5c518", Pat = "none", Out = "#0b090f" },
            new() { Id = "siyam", Name = "Siyam", Base = "#efe0c4", Light = "#fbf3e4", Dark = "#5b3f2e", Eye = "#3f8fe0", Pat = "points" },
            new() { Id = "tekir", Name = "Tekir", Base = "#8f8f99", Light = "#e4e4ea", Dark = "#55555f", Eye = "#3fae49", Pat = "tabby" },
            new() { Id = "alaca", Name = "Alaca", Base = "#f7f1e8", Light = "#ffffff", Dark = "#2e2a36", Eye = "#2a1a0e", Pat = "calico", Patch = "#e9852f" },
            new() { Id = "smokin", Name = "Smokin", Base = "#26232c", Light = "#f4f1ea", Dark = "#15131a", Eye = "#7fd36b", Pat = "none", Out = "#0b090f" },
            new() { Id = "pamuk", Name = "Pamuk", Base = "#f6f3ee", Light = "#ffffff", Dark = "#bdb5aa", Eye = "#4a9be8", Pat = "none" },
            new() { Id = "sarman", Name = "Sarman", Base = "#f0c27a", Light = "#fff1d6", Dark = "#c98f3e", Eye = "#4d3a1a", Pat = "tabby" },
            new() { Id = "duman", Name = "Duman", Base = "#6f7f95", Light = "#a9b6c8", Dark = "#4c5a6e", Eye = "#5fd38a", Pat = "none" },
            new() { Id = "kahve", Name = "Kahve", Base = "#8a5a36", Light = "#d9b48c", Dark = "#4e2f19", Eye = "#9acd32", Pat = "tabby" },
            new() { Id = "sfenks", Name = "Sfenks", Base = "#e9b7a6", Light = "#f6d8cc", Dark = "#c98a78", Eye = "#56b0c9", Pat = "tabby" },
            new() { Id = "zencefil", Name = "Zencefil", Base = "#e57a2c", Light = "#ffffff", Dark = "#a84f14", Eye = "#2a1a0e", Pat = "none" },
        };

        public static readonly string[,] Accs =
        {
            { "yok", "Aksesuarsız" }, { "tac", "Taç" }, { "kurdele", "Kurdele" }, { "bere", "Bere" }, { "gozluk", "Gözlük" }, { "cicek", "Çiçek" },
        };

        public static int AccCount => Accs.GetLength(0);
        public static string AccId(int i) => Accs[i, 0];
        public static string AccName(int i) => Accs[i, 1];

        private static readonly int[] Lp = { 0, 1, 0, -1 };
        private static readonly Dictionary<string, Sprite[][]> Cache = new();

        /// <summary>Kareler [yön][kare]; yön sırası <see cref="Facing"/> (aşağı, yukarı, sol, sağ).</summary>
        public static Sprite[][] Frames(int cat, Color32 band, int acc)
        {
            string key = $"{cat}_{band.r}_{band.g}_{band.b}_{acc}";
            if (Cache.TryGetValue(key, out var r) && r[0][0] != null) return r; // yok edilmişse yeniden çiz
            var c = Cats[Mathf.Clamp(cat, 0, Cats.Length - 1)];
            string a = AccId(Mathf.Clamp(acc, 0, AccCount - 1));
            r = new Sprite[4][];
            for (int d = 0; d < 4; d++) r[d] = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                r[(int)Facing.Down][f] = Draw(c, band, "down", f, a).ToSprite();
                r[(int)Facing.Up][f] = Draw(c, band, "up", f, a).ToSprite();
                var right = Draw(c, band, "right", f, a);
                r[(int)Facing.Right][f] = right.ToSprite();
                r[(int)Facing.Left][f] = right.Flipped().ToSprite();
            }
            Cache[key] = r;
            return r;
        }

        public static PixelGrid Draw(CatDef c, Color32 band, string dir, int f, string acc)
        {
            var g = new PixelGrid(22);
            const int o = 2;
            void S(float x, float y, Color32 col) => g.Set(x + o, y + o, col);
            void P(float x, float y, Color32 col) => g.Paint(x + o, y + o, col);
            void E(float cx, float cy, float rx, float ry, Color32 col, bool only = false) => g.Ell(cx + o, cy + o, rx, ry, col, only);
            void Rc(int x, int y, int w, int h, Color32 col) => g.Rect(x + o, y + o, w, h, col);

            int lp = Lp[f], hb = f % 2 == 1 ? -1 : 0, tw = Lp[f];
            Color32 bas = PixelGrid.Hex(c.Base), light = PixelGrid.Hex(c.Light), dark = PixelGrid.Hex(c.Dark), eye = PixelGrid.Hex(c.Eye);
            Color32 outC = c.Out != null ? PixelGrid.Hex(c.Out) : PixelGrid.Mix(c.Dark, "#120c08", .55f);
            Color32 shade = PixelGrid.Mix(c.Base, c.Dark, .45f), bandD = PixelGrid.Mix(band, PixelGrid.Hex("#000000"), .35f);
            Color32 pink = PixelGrid.Hex("#f28aa0"), white = PixelGrid.Hex("#ffffff");
            Color32 patch = c.Patch != null ? PixelGrid.Hex(c.Patch) : bas;

            if (dir == "down" || dir == "up")
            {
                bool down = dir == "down";
                if (down)
                    foreach (var (x, y) in new[] { (13, 14), (14, 13), (15, 12), (15 + (tw > 0 ? 1 : 0), 11), (15 + (tw > 0 ? 1 : 0) + (tw < 0 ? -1 : 0), 10) })
                        S(x, y + hb, bas);
                int L = lp > 0 ? -1 : 0, R = lp < 0 ? -1 : 0;
                var paw = down ? light : bas;
                Rc(5, 15 + L, 2, 2, paw); Rc(10, 15 + R, 2, 2, paw);
                E(8.5f, 13 + hb, 4.6f, 3.1f, bas);
                if (down) E(8.5f, 13.6f + hb, 2.2f, 1.9f, light, true);
                E(8.5f, 7 + hb, 6, 4.7f, bas);
                foreach (var (x, y) in new[] { (3, 1), (3, 2), (4, 2), (3, 3), (4, 3), (5, 3), (3, 4), (4, 4), (5, 4), (6, 4) })
                { S(x, y + hb, bas); S(17 - x, y + hb, bas); }
                if (down)
                    foreach (var (x, y) in new[] { (4, 3), (4, 4), (5, 4) }) { S(x, y + hb, pink); S(17 - x, y + hb, pink); }

                if (c.Pat == "tabby")
                {
                    var st = down
                        ? new[] { (8, 3), (9, 3), (8, 4), (9, 4), (6, 4), (11, 4) }
                        : new[] { (6, 4), (7, 4), (10, 4), (11, 4), (5, 6), (6, 6), (11, 6), (12, 6), (7, 8), (8, 8), (9, 8), (10, 8), (5, 12), (12, 12), (5, 14), (12, 14) };
                    foreach (var (x, y) in st) P(x, y + hb, dark);
                }
                if (c.Pat == "points")
                {
                    foreach (var (x, y) in new[] { (3, 1), (3, 2), (4, 2), (3, 3), (14, 1), (14, 2), (13, 2), (14, 3) }) P(x, y + hb, dark);
                    if (down) E(8.5f, 8.6f + hb, 3.4f, 2.4f, dark, true);
                    Rc(5, 16 + L, 2, 1, dark); Rc(10, 16 + R, 2, 1, dark);
                }
                if (c.Pat == "calico")
                {
                    E(5, 5 + hb, 2.8f, 2.4f, patch, true); E(12.5f, 4 + hb, 2.3f, 2, dark, true); E(11, 13 + hb, 2.4f, 1.8f, patch, true);
                    if (!down) E(6, 12 + hb, 2, 1.6f, dark, true);
                }

                if (down)
                {
                    E(8.5f, 9.3f + hb, 2.6f, 1.3f, light, true);
                    foreach (var (x, y) in new[] { (5, 6), (6, 6), (5, 7), (6, 7) }) { S(x, y + hb, eye); S(x + 6, y + hb, eye); }
                    S(5, 6 + hb, white); S(11, 6 + hb, white);
                    S(8, 8 + hb, pink); S(9, 8 + hb, pink); S(8, 9 + hb, outC); S(9, 9 + hb, outC);
                }
                else
                {
                    var tail = c.Pat == "points" || c.Pat == "calico" ? dark : bas;
                    foreach (var (x, y) in new[] { (10, 16), (11, 16), (12, 15), (13, 14), (14, 13), (14 + (tw > 0 ? 1 : 0), 12), (14 + tw, 11) })
                        S(x, y + hb, tail);
                }

                Rc(4, 11 + hb, 10, 1, band); Rc(5, 12 + hb, 8, 1, down ? band : bas);
                if (down) { Rc(7, 12 + hb, 4, 1, band); Rc(8, 13 + hb, 2, 1, bandD); }
                else { S(8, 12 + hb, bandD); S(9, 12 + hb, bandD); }
            }
            else
            {
                var tailC = c.Pat == "points" ? dark : bas;
                foreach (var (x, y) in new[] { (2, 12), (1, 11), (1, 10), (0 + (tw > 0 ? 1 : 0), 9), (0 + (tw > 0 ? 1 : 0) + (tw < 0 ? 1 : 0), 8) })
                    S(x, y + hb, tailC);
                var legs = new[] { (3, lp), (5, -lp), (10, -lp), (12, lp) };
                for (int i = 0; i < legs.Length; i++)
                {
                    var (x, of) = legs[i];
                    int lift = of > 0 ? -1 : 0;
                    Rc(x + of, 15 + lift, 1, 2, i % 2 == 1 ? bas : shade);
                    if (c.Pat == "points") S(x + of, 16 + lift, dark);
                }
                E(7.5f, 12.6f + hb, 5.6f, 3, bas); E(10.5f, 13.6f + hb, 2, 1.6f, light, true);
                E(11.5f, 7 + hb, 5, 4.4f, bas);
                foreach (var (x, y) in new[] { (9, 1), (9, 2), (10, 2), (8, 3), (9, 3), (10, 3), (13, 1), (13, 2), (14, 2), (12, 3), (13, 3), (14, 3) })
                    S(x, y + hb, bas);
                S(13, 2 + hb, pink); S(13, 3 + hb, pink);
                if (c.Pat == "tabby")
                    foreach (var (x, y) in new[] { (10, 4), (11, 4), (9, 6), (4, 10), (4, 11), (7, 10), (7, 11), (10, 10) }) P(x, y + hb, dark);
                if (c.Pat == "points")
                {
                    foreach (var (x, y) in new[] { (9, 1), (9, 2), (10, 2), (13, 1), (14, 2) }) P(x, y + hb, dark);
                    E(15, 8.4f + hb, 2.6f, 2.2f, dark, true);
                }
                if (c.Pat == "calico")
                {
                    E(9, 5 + hb, 2.4f, 2, patch, true); E(5, 11.5f + hb, 2.6f, 1.8f, dark, true); E(9.5f, 12 + hb, 1.6f, 1.4f, patch, true);
                }
                E(15, 8.8f + hb, 1.9f, 1.2f, light, true);
                S(13, 6 + hb, eye); S(14, 6 + hb, eye); S(13, 7 + hb, eye); S(14, 7 + hb, eye); S(14, 6 + hb, white); S(16, 8 + hb, pink);
                Rc(10, 10 + hb, 3, 2, band); S(12, 12 + hb, band); S(11, 12 + hb, bandD); S(10, 10 + hb, bandD);
            }

            if (acc != null && acc != "yok") Accessory(S, acc, dir, hb);

            // Alt kenar gölgesi, sonra kontur.
            int n = g.N;
            var copy = (Color32[])g.A.Clone();
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool below = y + 1 < n && !PixelGrid.Empty(copy[(y + 1) * n + x]);
                if (PixelGrid.Same(copy[y * n + x], bas) && !below) g.A[y * n + x] = shade;
            }
            g.Outline(outC);
            return g;
        }

        private static void Accessory(System.Action<float, float, Color32> s, string acc, string dir, int hb)
        {
            Color32 H(string h) => PixelGrid.Hex(h);
            var G = H("#f5c518"); var Gd = H("#c99a0a"); var R = H("#e8455c"); var P = H("#ff6fae"); var Pd = H("#c2367a");
            var B = H("#3d6fd6"); var Bw = H("#f2f2f2"); var K = H("#1a1a1a"); var L = H("#4a5a7a"); var W = H("#ffffff"); var Y = H("#f5c518");
            bool side = dir == "right";
            void Put(float x, float y, Color32 c) => s(x, y + hb, c);

            switch (acc)
            {
                case "tac":
                {
                    int x0 = side ? 10 : 6;
                    foreach (int x in new[] { 0, 2, 3, 5 }) Put(x0 + x, 0, G);
                    for (int x = 0; x < 6; x++) { Put(x0 + x, 1, G); Put(x0 + x, 2, x == 2 || x == 3 ? R : Gd); }
                    break;
                }
                case "kurdele":
                {
                    int cx = side ? 11 : 12, cy = side ? 2 : 3;
                    foreach (var (a, b) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1), (-1, 0), (1, 0) }) Put(cx + a, cy + b, P);
                    Put(cx, cy, Pd);
                    break;
                }
                case "bere":
                {
                    int x0 = side ? 8 : 4, w = side ? 8 : 10;
                    for (int y = 1; y <= 3; y++)
                    for (int x = 0; x < w; x++)
                        Put(x0 + x, y, y == 3 ? Bw : B);
                    for (int x = 1; x < w - 1; x++) Put(x0 + x, 0, B);
                    Put(x0 + w / 2 - 1, -1, W); Put(x0 + w / 2, -1, W);
                    break;
                }
                case "gozluk":
                {
                    if (dir == "up") return;
                    var lens = H("#8fa6d6");
                    if (side)
                    {
                        for (int x = 12; x <= 15; x++) { Put(x, 6, K); Put(x, 7, L); }
                        Put(11, 6, K); Put(10, 6, K); Put(13, 7, lens);
                    }
                    else
                    {
                        foreach (int x0 in new[] { 4, 10 })
                            for (int x = 0; x < 4; x++) { Put(x0 + x, 6, K); Put(x0 + x, 7, L); }
                        Put(8, 6, K); Put(9, 6, K); Put(5, 7, lens); Put(11, 7, lens);
                    }
                    break;
                }
                case "cicek":
                {
                    int cx = side ? 9 : 4, cy = 2;
                    Put(cx, cy, Y);
                    foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Put(cx + a, cy + b, W);
                    break;
                }
            }
        }
    }
}
