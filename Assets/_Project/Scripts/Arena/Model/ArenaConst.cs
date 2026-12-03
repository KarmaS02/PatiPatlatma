using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena
{
    /// <summary>
    /// Pati Arena sabitleri (referans: game.js). Koordinatlar referanstaki gibidir: x sütun, y satır, y AŞAĞI artar.
    /// Görünüm katmanı dünyaya çevirirken y'yi ters çevirir.
    /// </summary>
    public static class ArenaConst
    {
        public const int W = 15, H = 13;
        public const float Fuse = 2.2f, FlameTime = 0.55f, Radius = 0.36f;
        public const float BaseSpeed = 3.4f, SpeedStep = 0.6f, MaxSpeed = 5.8f;

        public static readonly string[] ColorHex = { "#ff5d8f", "#3d8bfd", "#43b649", "#f2a516" };
        public static readonly Vector2Int[] Spawn = { new(1, 1), new(13, 11), new(13, 1), new(1, 11) };
        public static readonly Vector2Int[] Dirs = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };

        public static int Key(int c, int r) => r * W + c;
        public static int Key(Vector2Int v) => v.y * W + v.x;

        /// <summary>Yürüyen bant oku → yön ('>' sağ, 'v' aşağı ...). Bant değilse false.</summary>
        public static bool ConveyorDir(char s, out Vector2Int dir)
        {
            switch (s)
            {
                case '>': dir = new Vector2Int(1, 0); return true;
                case '<': dir = new Vector2Int(-1, 0); return true;
                case 'v': dir = new Vector2Int(0, 1); return true;
                case '^': dir = new Vector2Int(0, -1); return true;
                default: dir = default; return false;
            }
        }
    }

    /// <summary>Unity rastgele üretecine ince sarmalayıcı (referanstaki rnd/pick).</summary>
    public static class Rng
    {
        public static float Value => Random.value;
        public static float Range(float a, float b) => a + Random.value * (b - a);
        public static T Pick<T>(IReadOnlyList<T> list) => list[Mathf.Min(list.Count - 1, (int)(Random.value * list.Count))];

        public static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = (int)(Random.value * (i + 1));
                if (j > i) j = i;
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>JavaScript Math.round: yarımlar yukarı yuvarlanır (C#'ın banker yuvarlaması değil).</summary>
        public static int JsRound(float v) => Mathf.FloorToInt(v + 0.5f);
    }

    /// <summary>Kural seçenekleri (referans: RULES). Arayüzden değişir, tur başında misafire gönderilir.</summary>
    public sealed class MatchRules
    {
        public int Wins = 3;
        public int Hp = 3;
        public int Time = 90;
        public float Drops = 0.35f;
        public bool Curse = true;

        public MatchRules Clone() => (MatchRules)MemberwiseClone();
    }

    /// <summary>Bir arenanın tanımı: ad, tema, özel mekanik ve metin düzeni (ilk satır ÜST satır).</summary>
    public sealed class ArenaDef
    {
        public readonly string Id, Name, Theme, Mech, Desc;
        public readonly string[] Layout;

        public ArenaDef(string id, string name, string theme, string mech, string desc, string[] layout)
        {
            Id = id; Name = name; Theme = theme; Mech = mech; Desc = desc; Layout = layout;
        }

        public bool IsDark => Id == "cati";
    }

    /// <summary>Beş arena (referans: ARENAS dizisi, düzen dizeleri birebir).</summary>
    public static class ArenaDefs
    {
        public static readonly ArenaDef[] All =
        {
            new("salon", "Salon", "salon", "Klasik", "Tırmalama kuleleri arasında klasik kapışma.", Classic()),
            new("mutfak", "Mutfak", "mutfak", "Kaygan su", "Suya basan kedi bir şeye çarpana kadar kayar.", new[]
            {
                "###############", "#.............#", "#.#.#.#.#.#.#.#", "#...wwwwwww...#", "#.#.#.#w#.#.#.#", "#......w......#",
                "#.#.#wwwww#.#.#", "#......w......#", "#.#.#.#w#.#.#.#", "#...wwwwwww...#", "#.#.#.#.#.#.#.#", "#.............#", "###############",
            }),
            new("bahce", "Bahçe", "bahce", "Kedi tünelleri", "Aynı renkli tünele giren kedi öbür uçtan çıkar.", new[]
            {
                "###############", "#.....,,,.....#", "#.##..#.#..##.#", "#.#A.......B#.#", "#....#,,,#....#", "#.#..#...#..#.#",
                "#,,.........,,#", "#.#..#...#..#.#", "#....#,,,#....#", "#.#B.......A#.#", "#.##..#.#..##.#", "#.....,,,.....#", "###############",
            }),
            new("cati", "Çatı katı", "cati", "Karanlık", "Işıklar kapalı. Sadece kedinin çevresi ve yumaklar aydınlık.", new[]
            {
                "###############", "#.............#", "#.#.##...##.#.#", "#.............#", "#.##.#.#.#.##.#", "#.....#.#.....#",
                "#.#.#.....#.#.#", "#.....#.#.....#", "#.##.#.#.#.##.#", "#.............#", "#.#.##...##.#.#", "#.............#", "###############",
            }),
            new("camasir", "Çamaşırhane", "camasir", "Yürüyen bant", "Bantlar kedileri ve yumakları ok yönünde taşır.", new[]
            {
                "###############", "#.............#", "#.#.#.#.#.#.#.#", "#..>>>>>>>>v..#", "#.#^#.#.#.#v#.#", "#..^.......v..#",
                "#.#^#.#.#.#v#.#", "#..^.......v..#", "#.#^#.#.#.#v#.#", "#..^<<<<<<<<..#", "#.#.#.#.#.#.#.#", "#.............#", "###############",
            }),
        };

        public static ArenaDef ById(string id)
        {
            foreach (var a in All) if (a.Id == id) return a;
            return All[0];
        }

        private static string[] Classic()
        {
            var rows = new string[ArenaConst.H];
            for (int r = 0; r < ArenaConst.H; r++)
            {
                var chars = new char[ArenaConst.W];
                for (int c = 0; c < ArenaConst.W; c++)
                    chars[c] = r == 0 || c == 0 || r == ArenaConst.H - 1 || c == ArenaConst.W - 1 || (r % 2 == 0 && c % 2 == 0) ? '#' : '.';
                rows[r] = new string(chars);
            }
            return rows;
        }
    }
}
