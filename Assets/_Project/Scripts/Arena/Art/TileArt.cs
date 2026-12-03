using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.Art
{
    /// <summary>Bir arenanın karoları: 2 zemin, iç duvar, kenar duvarı.</summary>
    public sealed class ThemeArt
    {
        public Sprite[] Floor;
        public Sprite Wall, Edge;
    }

    /// <summary>Arena karoları, özel zeminler, kutu, yumak ve alev (referans: pixel.js birebir, 16x16).</summary>
    public static class TileArt
    {
        private static Dictionary<string, ThemeArt> _themes;
        private static readonly Dictionary<string, Sprite> Cache = new();

        private static Sprite Cached(string key, System.Func<PixelGrid> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make().ToSprite(); // sahne boşaltımında yok edildiyse yeniden üret
            return s;
        }

        public static ThemeArt Theme(string id)
        {
            if (_themes != null && _themes["salon"].Wall == null) _themes = null; // sprite'lar yok edildiyse yeniden çiz
            _themes ??= new Dictionary<string, ThemeArt>
            {
                ["salon"] = new() { Floor = new[] { Planks(0, "#c99560", "#a8733f", "#dcab74").ToSprite(), Planks(1, "#c99560", "#a8733f", "#dcab74").ToSprite() }, Wall = Post(false).ToSprite(), Edge = Post(true).ToSprite() },
                ["mutfak"] = new() { Floor = new[] { Tiles(0, "#eef3f7", "#cddff0", "#b6c6d6").ToSprite(), Tiles(1, "#eef3f7", "#cddff0", "#b6c6d6").ToSprite() }, Wall = Cabinet(false).ToSprite(), Edge = Cabinet(true).ToSprite() },
                ["bahce"] = new() { Floor = new[] { Grass(0).ToSprite(), Grass(1).ToSprite() }, Wall = Bush().ToSprite(), Edge = Fence().ToSprite() },
                ["cati"] = new() { Floor = new[] { Planks(0, "#7a5638", "#5a3d26", "#8f6a48").ToSprite(), Planks(2, "#7a5638", "#5a3d26", "#8f6a48").ToSprite() }, Wall = Trunk().ToSprite(), Edge = Brick().ToSprite() },
                ["camasir"] = new() { Floor = new[] { Tiles(0, "#dde2e8", "#cfd6de", "#b3bcc6").ToSprite(), Tiles(1, "#dde2e8", "#cfd6de", "#b3bcc6").ToSprite() }, Wall = Washer(false).ToSprite(), Edge = Washer(true).ToSprite() },
            };
            return _themes.TryGetValue(id, out var t) ? t : _themes["salon"];
        }

        public static Sprite Puddle(int fr) => Cached("puddle" + fr, () => PuddleGrid(fr));
        public static Sprite Tunnel(bool b) => Cached("tunnel" + b, () => TunnelGrid(b ? "#8a5cd6" : "#e8455c"));
        public static Sprite Box(int v) => Cached("box" + v, () => BoxGrid(v));
        public static Sprite Yarn(Color32 col) => Cached($"yarn{col.r}_{col.g}_{col.b}", () => YarnGrid(col));
        public static Sprite Flame(char kind, int fr) => Cached($"flame{kind}{fr}", () => FlameGrid(kind, fr));

        public static Sprite Conveyor(char dir, int fr) => Cached($"belt{dir}{fr}", () =>
        {
            int q = dir switch { '>' => 0, 'v' => 1, '<' => 2, _ => 3 };
            return Belt(fr).Rotated(q);
        });

        private static PixelGrid Planks(int v, string b, string ln, string hi)
        {
            var g = new PixelGrid(16);
            g.Rect(0, 0, 16, 16, b);
            int[] sxs = { 5, 12, 2, 9 };
            for (int r = 0; r < 4; r++)
            {
                g.Rect(0, r * 4 + 3, 16, 1, ln);
                int sx = sxs[(r + v) % 4];
                g.Rect(sx, r * 4, 1, 3, ln);
                g.Set((sx + 6) % 16, r * 4 + 1, hi); g.Set((sx + 9) % 16, r * 4 + 1, hi); g.Set((sx + 3) % 16, r * 4 + 2, hi);
            }
            return g;
        }

        private static PixelGrid Tiles(int v, string a, string b, string gr)
        {
            var g = new PixelGrid(16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                g.Set(x, y, ((x >> 3) + (y >> 3) + v) % 2 == 1 ? a : b);
            g.Rect(0, 0, 16, 1, gr); g.Rect(0, 8, 16, 1, gr); g.Rect(0, 0, 1, 16, gr); g.Rect(8, 0, 1, 16, gr);
            return g;
        }

        private static PixelGrid Grass(int v)
        {
            var g = new PixelGrid(16);
            g.Rect(0, 0, 16, 16, v == 1 ? "#69ad4b" : "#72b553");
            foreach (var (x0, y) in new[] { (2, 3), (9, 1), (13, 6), (5, 10), (11, 12), (1, 13), (7, 6) })
            {
                int x = (x0 + v * 5) % 16;
                g.Set(x, y, "#4e8f37"); g.Set(x, y + 1, "#4e8f37"); g.Set(x + 1, y, "#8fd36a");
            }
            return g;
        }

        private static PixelGrid Post(bool edge)
        {
            var g = new PixelGrid(16);
            string c1 = edge ? "#5d4a6e" : "#76619a", c2 = edge ? "#463656" : "#57467a", c3 = edge ? "#7a6690" : "#9581b8";
            g.Rect(0, 0, 16, 16, c2); g.Rect(0, 0, 16, 14, c1); g.Rect(1, 1, 14, 1, c3);
            g.Ell(8, 7, 5.2f, 5.2f, "#9c7a45"); g.Ell(8, 6.6f, 4.6f, 4.6f, "#d9bd84");
            foreach (float r in new[] { 2.2f, 3.6f })
                for (double a = 0; a < 6.3; a += .35)
                    g.Set(8 + (float)System.Math.Cos(a) * r - .5f, 6.6f + (float)System.Math.Sin(a) * r - .5f, "#b8975a");
            g.Set(6, 4, "#f0dcae"); g.Set(7, 4, "#f0dcae");
            return g;
        }

        private static PixelGrid Cabinet(bool edge)
        {
            var g = new PixelGrid(16);
            string w = edge ? "#8d6242" : "#b5835a", wd = edge ? "#6a4630" : "#8a5f3d", top = edge ? "#bdb5a8" : "#ece6dc";
            g.Rect(0, 0, 16, 16, wd); g.Rect(0, 0, 16, 14, w); g.Rect(0, 0, 16, 4, top); g.Rect(0, 4, 16, 1, "#a9a196");
            g.Rect(1, 9, 14, 1, wd); g.Rect(6, 6, 4, 1, "#e8e2d6"); g.Rect(6, 11, 4, 1, "#e8e2d6");
            g.Rect(7, 0, 1, 4, PixelGrid.Mix(top, "#000000", .08f));
            return g;
        }

        private static PixelGrid Bush()
        {
            var g = new PixelGrid(16);
            g.Ell(8, 9, 7.4f, 6.6f, "#2f6e2c"); g.Ell(8, 8, 6.8f, 6, "#3f8f3a"); g.Ell(6.5f, 6, 3.5f, 2.6f, "#5fb352", true);
            foreach (var (x, y) in new[] { (4, 9), (11, 7), (9, 11), (6, 4) }) { g.Paint(x, y, "#ff8fb8"); g.Paint(x + 1, y, "#ffd2e3"); }
            g.Outline("#1f4a1d");
            return g;
        }

        private static PixelGrid Fence()
        {
            var g = new PixelGrid(16);
            g.Rect(0, 0, 16, 16, "#6aa84f");
            for (int x = 0; x < 16; x += 4) { g.Rect(x, 1, 3, 14, "#c48f57"); g.Rect(x, 1, 3, 1, "#e0b07a"); g.Rect(x + 1, 0, 1, 1, "#c48f57"); }
            g.Rect(0, 5, 16, 2, "#9c6c3c"); g.Rect(0, 11, 16, 2, "#9c6c3c");
            return g;
        }

        private static PixelGrid Trunk()
        {
            var g = new PixelGrid(16);
            g.Rect(1, 2, 14, 13, "#4a2c17"); g.Rect(2, 3, 12, 11, "#8b5a2b"); g.Rect(2, 3, 12, 4, "#a06a35"); g.Rect(2, 7, 12, 1, "#4a2c17");
            g.Rect(4, 3, 1, 11, "#c9a24b"); g.Rect(11, 3, 1, 11, "#c9a24b"); g.Rect(7, 6, 2, 3, "#e6c35c"); g.Set(7, 8, "#4a2c17");
            return g;
        }

        private static PixelGrid Brick()
        {
            var g = new PixelGrid(16);
            g.Rect(0, 0, 16, 16, "#c9a08a");
            for (int r = 0; r < 4; r++)
            {
                int o = r % 2 == 1 ? 4 : 0;
                for (int x = -4; x < 16; x += 8) g.Rect(x + o, r * 4, 7, 3, r % 2 == 1 ? "#8e4a3a" : "#9c5544");
            }
            return g;
        }

        private static PixelGrid Washer(bool edge)
        {
            var g = new PixelGrid(16);
            if (edge)
            {
                g.Rect(0, 0, 16, 16, "#8796a8");
                for (int y = 0; y < 16; y += 4) g.Rect(0, y, 16, 1, "#6f7d8e");
                for (int r = 0; r < 4; r++) g.Rect((r % 2) * 4 + 2, r * 4, 1, 4, "#6f7d8e");
                return g;
            }
            g.Rect(1, 1, 14, 15, "#9aa5b1"); g.Rect(1, 1, 14, 13, "#f2f4f6"); g.Rect(1, 1, 14, 3, "#dfe4ea"); g.Set(3, 2, "#6fbf73"); g.Rect(10, 2, 3, 1, "#9aa5b1");
            g.Ell(8, 9, 4.6f, 4.4f, "#5d6b7a"); g.Ell(8, 9, 3.6f, 3.4f, "#8fd0ff");
            g.Set(6, 8, "#ffffff"); g.Set(9, 10, "#d6f0ff"); g.Set(7, 11, "#d6f0ff");
            return g;
        }

        private static PixelGrid BoxGrid(int v)
        {
            var g = new PixelGrid(16);
            string o = "#6e4521", b = "#d89c5b", t = "#e9b77a", d = "#b17840", tape = "#f1dcab";
            g.Rect(1, 2, 14, 13, o); g.Rect(2, 3, 12, 8, t); g.Rect(2, 11, 12, 3, d); g.Rect(2, 10, 12, 1, b); g.Rect(7, 3, 2, 8, tape);
            g.Rect(7, 11, 2, 3, "#d8c08f"); g.Rect(2, 6, 5, 1, b); g.Rect(9, 6, 5, 1, b);
            if (v == 1) foreach (var (x, y) in new[] { (4, 12), (3, 11), (5, 11), (4, 13), (3, 13), (5, 13) }) g.Set(x + 7, y, o);
            if (v == 2) { g.Set(3, 4, b); g.Set(4, 4, b); g.Set(12, 4, b); }
            return g;
        }

        private static PixelGrid PuddleGrid(int fr)
        {
            var g = new PixelGrid(16);
            g.Ell(8, 8.5f, 7.6f, 6.8f, "#4f9bd1"); g.Ell(8, 8, 7, 6.2f, "#7fc4f0");
            for (int i = 0; i < 5; i++) g.Paint(3 + i + fr * 2, 5 + (i >> 1), "#c8ecff");
            g.Paint(10 - fr, 11, "#c8ecff"); g.Paint(11 - fr, 11, "#c8ecff");
            return g;
        }

        private static PixelGrid TunnelGrid(string col)
        {
            var g = new PixelGrid(16);
            var d = PixelGrid.Mix(col, "#000000", .4f);
            g.Ell(8, 9, 7.6f, 6.4f, d); g.Ell(8, 8.4f, 7, 5.8f, col); g.Ell(8, 8.6f, 4.6f, 3.8f, "#1e1424"); g.Ell(8, 9.2f, 3.6f, 2.6f, "#2d2035", true);
            var lt = PixelGrid.Mix(col, "#ffffff", .45f);
            for (double a = 0; a < 6.3; a += .7) g.Paint(8 + (float)System.Math.Cos(a) * 6, 8.4f + (float)System.Math.Sin(a) * 5, lt);
            return g;
        }

        private static PixelGrid Belt(int fr)
        {
            var g = new PixelGrid(16);
            g.Rect(0, 0, 16, 16, "#3c4148"); g.Rect(0, 0, 16, 2, "#23272c"); g.Rect(0, 14, 16, 2, "#23272c");
            for (int k = -1; k < 3; k++)
            {
                int x0 = k * 6 + fr * 3;
                for (int i = 0; i < 4; i++)
                {
                    g.Set(x0 + i, 4 + i, "#f2b134"); g.Set(x0 + i, 11 - i, "#f2b134");
                    g.Set(x0 + i + 1, 4 + i, "#f2b134"); g.Set(x0 + i + 1, 11 - i, "#f2b134");
                }
            }
            for (int x = 0; x < 16; x += 3) { g.Set(x, 1, "#5a6068"); g.Set(x + 1, 14, "#5a6068"); }
            return g;
        }

        private static PixelGrid YarnGrid(Color32 col)
        {
            var g = new PixelGrid(16);
            var dk = PixelGrid.Mix(col, PixelGrid.Hex("#000000"), .4f);
            var lt = PixelGrid.Mix(col, PixelGrid.Hex("#ffffff"), .45f);
            g.Ell(8, 9, 6, 6, dk); g.Ell(8, 8.6f, 5.4f, 5.4f, col);
            for (int a = -1; a <= 1; a++)
                for (int t = 0; t < 9; t++) g.Paint(5 + a * 3 + t * .2f, 4 + t, lt);
            for (int t = 0; t < 8; t++) g.Paint(3 + t, 7 + t * .3f, lt);
            g.Set(13, 3, dk); g.Set(14, 2, dk); g.Set(15, 2, dk);
            g.Outline("#3a2516");
            return g;
        }

        private static PixelGrid FlameGrid(char kind, int fr)
        {
            var g = new PixelGrid(16);
            var o = PixelGrid.Hex("#e2492a"); var m = PixelGrid.Hex("#ff9b2f"); var c = PixelGrid.Hex("#ffe066");
            int W(int i, int b) => b + ((i * 7 + fr * 5) % 3 == 0 ? 1 : 0);
            for (int i = 0; i < 16; i++)
            {
                int a = W(i, 6), b = W(i + 3, 4), k = W(i + 5, 2);
                if (kind != 'v')
                {
                    for (int y = 8 - a; y < 8 + a; y++) g.Set(i, y, o);
                    for (int y = 8 - b; y < 8 + b; y++) g.Set(i, y, m);
                    for (int y = 8 - k; y < 8 + k; y++) g.Set(i, y, c);
                }
                if (kind != 'h')
                {
                    for (int x = 8 - a; x < 8 + a; x++) g.Set(x, i, o);
                    for (int x = 8 - b; x < 8 + b; x++) g.Set(x, i, m);
                    for (int x = 8 - k; x < 8 + k; x++) g.Set(x, i, c);
                }
            }
            if (kind == 'm') { g.Ell(8, 8, 7, 7, o); g.Ell(8, 8, 5, 5, m); g.Ell(8, 8, 3, 3, c); }
            return g;
        }
    }
}
