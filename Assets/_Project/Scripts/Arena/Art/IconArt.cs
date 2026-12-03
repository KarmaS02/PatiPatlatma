using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.Art
{
    /// <summary>Güçlendirme ve künye ikonları (referans: pixel.js ICON birebir).</summary>
    public static class IconArt
    {
        private static readonly Dictionary<string, (string[] rows, Dictionary<char, string> map)> Defs = new()
        {
            ["heart"] = (new[] { ".RR.RR.", "RRRRRRR", "RWRRRRR", ".RRRRR.", "..RRR..", "...R..." }, new() { ['R'] = "#e8455c", ['W'] = "#ffb3c0" }),
            ["heartE"] = (new[] { ".RR.RR.", "R..R..R", "R.....R", ".R...R.", "..R.R..", "...R..." }, new() { ['R'] = "#b89a86" }),
            ["fish"] = (new[] { "....BBB..", "B..BBBBB.", "BBBBBBKBB", "B..BBBBB.", "....BBB.." }, new() { ['B'] = "#3fb8a6", ['K'] = "#123b36" }),
            ["yarn"] = (new[] { "..YYY..", ".YLYYY.", "YYYLYYY", "YLYYLYY", "YYLYYYY", ".YYYLY.", "..YYY.Y" }, new() { ['Y'] = "#e0507f", ['L'] = "#ffc2d6" }),
            ["range"] = (new[] { "...A...", "..AAA..", ".A.A.A.", "AAAAAAA", ".A.A.A.", "..AAA..", "...A..." }, new() { ['A'] = "#f08a1d" }),
            ["shield"] = (new[] { "SSSSSSS", "SSSWSSS", "SSWWWSS", "SSSWSSS", ".SSSSS.", "..SSS..", "...S..." }, new() { ['S'] = "#4a8fe0", ['W'] = "#d6e8ff" }),
            ["kick"] = (new[] { "..BB...", "..BB...", "..BB...", "..BBBB.", "BBBBBBB", "BWBBBBB", ".BBBBB." }, new() { ['B'] = "#d9483b", ['W'] = "#ff9f94" }),
            ["curse"] = (new[] { "..GGG..", ".GgGGG.", "GGGgGgG", "GgGGgGG", "GGgGGgG", ".GGGgG.", "..GGG.." }, new() { ['G'] = "#6f7d3f", ['g'] = "#b7c27a" }),
            ["paw"] = (new[] { "..P.P..", "P.....P", "..PPP..", ".PPPPP.", ".PPPPP.", "..P.P.." }, new() { ['P'] = "#3a2516" }),
            ["pawE"] = (new[] { "..P.P..", "P.....P", "..PPP..", ".PPPPP.", ".PPPPP.", "..P.P.." }, new() { ['P'] = "#d8c3a5" }),
            ["skull"] = (new[] { ".SSSSS.", "SSSSSSS", "SKSSSKS", "SKSSSKS", "SSSKSSS", ".SSSSS.", ".S.S.S." }, new() { ['S'] = "#efe6d6", ['K'] = "#3a2516" }),
            ["box"] = (new[] { "OOOOOOO", "OTTWTTO", "OTTWTTO", "ODDDDDO", "ODDWDDO", "OOOOOOO" }, new() { ['O'] = "#6e4521", ['T'] = "#e9b77a", ['W'] = "#f1dcab", ['D'] = "#b17840" }),
        };

        private static readonly Dictionary<string, Sprite> Cache = new();

        public static PixelGrid Grid(string k)
        {
            var (rows, map) = Defs.TryGetValue(k, out var d) ? d : Defs["yarn"];
            var g = new PixelGrid(Mathf.Max(rows.Length, rows[0].Length));
            g.Rows(0, 0, rows, map);
            return g;
        }

        /// <summary>İkon sprite'ı (kare tuval; sol üst pivot).</summary>
        public static Sprite Get(string k)
        {
            if (!Cache.TryGetValue(k, out var s) || s == null) Cache[k] = s = Grid(k).ToSprite();
            return s;
        }
    }
}
