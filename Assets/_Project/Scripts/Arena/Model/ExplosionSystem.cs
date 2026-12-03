using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena
{
    /// <summary>
    /// Patlama ve zincir (soyutlama örneği). "+" şeklinde yayılır: duvarda durur, ilk kutuyu kırıp durur, yoldaki
    /// yumağı hemen patlatır. <see cref="Bomb.Exploding"/> bayrağı zincirde sonsuz döngüyü önler.
    /// </summary>
    public sealed class ExplosionSystem
    {
        private readonly Match _m;

        public ExplosionSystem(Match match) => _m = match;

        /// <summary>Patlamanın değeceği hücreler (merkez dahil). Bot da tehlike hesabında kullanır.</summary>
        public static List<Vector2Int> Blast(Board board, int c, int r, int range)
        {
            var cells = new List<Vector2Int> { new(c, r) };
            foreach (var d in ArenaConst.Dirs)
                for (int i = 1; i <= range; i++)
                {
                    int x = c + d.x * i, y = r + d.y * i;
                    int cell = board.Cell(x, y);
                    if (cell == 1 || cell < 0) break;
                    cells.Add(new Vector2Int(x, y));
                    if (cell == 2) break;
                }
            return cells;
        }

        public void Explode(Bomb b)
        {
            if (b.Exploding) return;
            b.Exploding = true;
            _m.Bombs.Remove(b);
            _m.PlaySound("boom");

            foreach (var v in Blast(_m.Board, b.C, b.R, b.Range))
            {
                char kind = v.x == b.C && v.y == b.R ? 'm' : v.x == b.C ? 'v' : 'h';
                _m.Flames.Add(new Flame { C = v.x, R = v.y, T = ArenaConst.FlameTime, Kind = kind, Owner = b.Owner });

                if (_m.Board.Cell(v) == 2)
                {
                    _m.Board.BreakCrate(v.x, v.y);
                    b.Owner.Stats.Boxes++;
                    if (Rng.Value < _m.Rules.Drops) _m.PowerUps.Add(PowerUpDrops.Random(v.x, v.y, _m.Rules));
                }
                else _m.PowerUps.RemoveAll(u => u.Wait <= 0 && u.C == v.x && u.R == v.y);

                var other = _m.BombAt(v.x, v.y);
                if (other != null) Explode(other);
            }
        }
    }
}
