using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PatiPatlatma.Arena
{
    /// <summary>
    /// 15x13 arena haritası (soyutlama: haritayı bilen tek sınıf). Engeller <see cref="Tile"/>, zemin mekanikleri
    /// <see cref="FloorSpecial"/> nesneleridir; tüneller çift olarak eşlenir. Ağ için dizeye çevrilebilir.
    /// </summary>
    public sealed class Board
    {
        private readonly Tile[,] _tiles = new Tile[ArenaConst.W, ArenaConst.H];
        private readonly FloorSpecial[,] _specials = new FloorSpecial[ArenaConst.W, ArenaConst.H];
        private readonly int[,] _boxVariant = new int[ArenaConst.W, ArenaConst.H];
        private readonly Dictionary<int, Vector2Int> _tunnels = new();

        public ArenaDef Def { get; private set; }

        public static bool InBounds(int c, int r) => c >= 0 && r >= 0 && c < ArenaConst.W && r < ArenaConst.H;

        /// <summary>0 boş, 1 duvar, 2 kutu; harita dışı -1 (referansta undefined).</summary>
        public int Cell(int c, int r) => InBounds(c, r) ? (_tiles[c, r]?.Code ?? 0) : -1;
        public int Cell(Vector2Int v) => Cell(v.x, v.y);
        public Tile TileAt(int c, int r) => InBounds(c, r) ? _tiles[c, r] : Wall.Instance;
        public FloorSpecial Special(int c, int r) => InBounds(c, r) ? _specials[c, r] : null;
        public char SpecialSymbol(int c, int r) => Special(c, r)?.Symbol ?? '\0';
        public int BoxVariant(int c, int r) => _boxVariant[c, r];

        public bool IsTunnel(int c, int r) => Special(c, r) is Tunnel;
        public bool TryTunnel(int c, int r, out Vector2Int exit) => _tunnels.TryGetValue(ArenaConst.Key(c, r), out exit);

        public bool TryConveyor(int c, int r, out Vector2Int dir)
        {
            if (Special(c, r) is Conveyor conv) { dir = conv.Dir; return true; }
            dir = default;
            return false;
        }

        public void BreakCrate(int c, int r) { if (_tiles[c, r] is Crate) _tiles[c, r] = null; }

        /// <summary>Ani ölüm: hücre kalıcı duvar olur, özel zemin silinir.</summary>
        public void Petrify(int c, int r)
        {
            _tiles[c, r] = Wall.Instance;
            _specials[c, r] = null;
        }

        /// <summary>Tur başında arenayı kurar: duvarlar, %62 kutu (doğma köşeleri hariç), özel zemin, tünel çiftleri.</summary>
        public static Board Generate(ArenaDef def)
        {
            var b = new Board { Def = def };
            var letters = new Dictionary<char, List<Vector2Int>>();
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++)
            {
                char ch = def.Layout[r][c];
                if (ch == '#') b._tiles[c, r] = Wall.Instance;
                else if (ch == '.' && !NearSpawn(c, r) && Rng.Value < 0.62f) b._tiles[c, r] = Crate.Instance;
                b._specials[c, r] = FloorSpecials.FromSymbol(ch);
                b._boxVariant[c, r] = Rng.Value < 0.15f ? 1 : Rng.Value < 0.2f ? 2 : 0;
                if (ch == 'A' || ch == 'B')
                {
                    if (!letters.TryGetValue(ch, out var list)) letters[ch] = list = new List<Vector2Int>();
                    list.Add(new Vector2Int(c, r));
                }
            }

            b.LinkTunnels(letters);
            return b;
        }

        private static bool NearSpawn(int c, int r)
        {
            foreach (var s in ArenaConst.Spawn)
                if (Mathf.Abs(s.x - c) + Mathf.Abs(s.y - r) <= 1) return true;
            return false;
        }

        private void LinkTunnels(Dictionary<char, List<Vector2Int>> letters)
        {
            _tunnels.Clear();
            foreach (var pair in letters.Values)
            {
                if (pair.Count < 2) continue;
                _tunnels[ArenaConst.Key(pair[0])] = pair[1];
                _tunnels[ArenaConst.Key(pair[1])] = pair[0];
            }
        }

        // ---------- Ağ: tur başında misafire tüm harita, durumda yalnız engel dizesi gider ----------

        public string EncodeCells()
        {
            var sb = new StringBuilder(ArenaConst.W * ArenaConst.H);
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++) sb.Append((char)('0' + Cell(c, r)));
            return sb.ToString();
        }

        public string EncodeSpecials()
        {
            var sb = new StringBuilder(ArenaConst.W * ArenaConst.H);
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++) sb.Append(_specials[c, r]?.Symbol ?? '.');
            return sb.ToString();
        }

        public string EncodeVariants()
        {
            var sb = new StringBuilder(ArenaConst.W * ArenaConst.H);
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++) sb.Append((char)('0' + _boxVariant[c, r]));
            return sb.ToString();
        }

        public void ApplyCells(string g)
        {
            for (int i = 0; i < g.Length && i < ArenaConst.W * ArenaConst.H; i++)
            {
                int c = i % ArenaConst.W, r = i / ArenaConst.W;
                _tiles[c, r] = g[i] switch { '1' => Wall.Instance, '2' => Crate.Instance, _ => null };
            }
        }

        /// <summary>Misafir tarafı: tur başı mesajından haritayı kurar.</summary>
        public static Board Decode(ArenaDef def, string g, string sp, string bv)
        {
            var b = new Board { Def = def };
            b.ApplyCells(g);
            var letters = new Dictionary<char, List<Vector2Int>>();
            for (int i = 0; i < ArenaConst.W * ArenaConst.H; i++)
            {
                int c = i % ArenaConst.W, r = i / ArenaConst.W;
                char s = i < sp.Length ? sp[i] : '.';
                b._specials[c, r] = s == '.' ? null : FloorSpecials.FromSymbol(s);
                b._boxVariant[c, r] = i < bv.Length ? bv[i] - '0' : 0;
                if (s == 'A' || s == 'B')
                {
                    if (!letters.TryGetValue(s, out var list)) letters[s] = list = new List<Vector2Int>();
                    list.Add(new Vector2Int(c, r));
                }
            }

            b.LinkTunnels(letters);
            return b;
        }
    }
}
