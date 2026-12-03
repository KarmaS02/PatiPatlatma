using System.Collections.Generic;
using UnityEngine;
using static PatiPatlatma.Arena.AI.BotPathing;

namespace PatiPatlatma.Arena.AI
{
    /// <summary>
    /// Bot girdisi (referans: botInput). Sıra: hedef hücreye yürü → tehlikedeysen kaç → yumak bırakmaya değer mi →
    /// tekme → güçlendirme / rakip / kutu / rakibe yaklaş. Seviye farkı <see cref="Difficulty"/> tablosundan gelir.
    /// </summary>
    public sealed class BotBrain : IInputSource
    {
        public InputFrame Read(Player p, Match m, float dt)
        {
            var d = Difficulty.Get(p.Diff);
            var cur = p.Cell;
            int ck = ArenaConst.Key(cur);
            var inp = InputFrame.None;
            float spd = p.EffectiveSpeed;
            Dictionary<int, float> map = null;
            Dictionary<int, float> M() => map ??= DangerMap(m);

            InputFrame Go(List<Vector2Int> path)
            {
                if (path != null && path.Count > 1) { p.BotTarget = path[1]; p.BotTargetT = 1.4f; }
                return inp;
            }

            if (p.BotTarget != null && (p.BotTargetT -= dt) < 0) p.BotTarget = null;
            if (p.BotTarget is { } tgt)
            {
                int tk = ArenaConst.Key(tgt);
                if (d.Timed && Unsafe(M(), tk, .35f) && !Unsafe(M(), ck, .35f)) p.BotTarget = null;
                else
                {
                    float tx = tgt.x + .5f, ty = tgt.y + .5f;
                    if (Mathf.Abs(p.X - tx) + Mathf.Abs(p.Y - ty) > .12f)
                    {
                        inp.Dx = Sgn(Rng.JsRound((tx - p.X) * 10));
                        if (inp.Dx == 0) inp.Dy = Sgn(Rng.JsRound((ty - p.Y) * 10));
                        return inp;
                    }
                    p.BotTarget = null;
                }
            }

            p.BotThink -= dt;
            var fl = new HashSet<int>();
            foreach (var f in m.Flames) fl.Add(ArenaConst.Key(f.C, f.R));

            bool danger = M().TryGetValue(ck, out float dv) && (d.Late > 8 || dv < d.Late);
            if (danger)
            {
                if (p.BotThink > 0) return inp;
                p.BotThink = Rng.Range(d.ThinkMin, d.ThinkMax) * .6f;
                if (Rng.Value < d.Mistake) return inp;
                var path = d.Timed ? Escape(m, cur, M(), spd, p.TpLock) : null;
                path ??= Bfs(m, cur, n => !M().ContainsKey(ArenaConst.Key(n)), n => fl.Contains(ArenaConst.Key(n)), p.TpLock);
                return Go(path);
            }

            if (p.BotThink > 0) return inp;
            p.BotThink = Rng.Range(d.ThinkMin, d.ThinkMax);

            if (Rng.Value < d.Mistake * .5f)
            {
                var opts = Neighbours(m, cur, null).FindAll(n => Walk(m, n) && !M().ContainsKey(ArenaConst.Key(n)));
                if (opts.Count > 0) { p.BotTarget = Rng.Pick(opts); p.BotTargetT = 1; }
                return inp;
            }

            var foes = m.Players.FindAll(q => q != p && q.Alive);
            bool canBomb = m.OwnedBombs(p) < p.MaxBombs && p.Curse != CurseType.Yasak && m.BombAt(cur.x, cur.y) == null
                           && !m.Board.IsTunnel(cur.x, cur.y);
            if (canBomb && TryBomb(p, m, d, cur, spd, foes, fl)) { inp.Bomb = true; return inp; }

            if (d.Kick && p.CanKick)
                foreach (var dir in ArenaConst.Dirs)
                {
                    int bx = cur.x + dir.x, by = cur.y + dir.y;
                    var b = m.BombAt(bx, by);
                    if (b == null || b.Slide != null) continue;
                    for (int i = 1; i < 8; i++)
                    {
                        int x = bx + dir.x * i, y = by + dir.y * i;
                        if (m.Board.Cell(x, y) != 0) break;
                        if (foes.Exists(q => q.Cell.x == x && q.Cell.y == y))
                        {
                            inp.Dx = dir.x; inp.Dy = dir.y; p.BotThink = .1f;
                            return inp;
                        }
                    }
                }

            System.Func<Vector2Int, bool> avoid = d.Timed
                ? n => M().ContainsKey(ArenaConst.Key(n))
                : n => fl.Contains(ArenaConst.Key(n)) || (M().TryGetValue(ArenaConst.Key(n), out float v) ? v : 9) < 1;

            List<Vector2Int> route = null;
            if (m.PowerUps.Count > 0 && Rng.Value < d.Pup)
                route = Bfs(m, cur, n => m.PowerUps.Exists(u => u.Wait <= 0 && u.C == n.x && u.R == n.y && !(d.AvoidCurse && u.Bad)),
                    avoid, p.TpLock);

            if (route == null && foes.Count > 0 && Rng.Value < (m.RoundT > 30 ? d.Aggr + .2f : d.Aggr))
            {
                var e = foes[0];
                foreach (var q in foes)
                    if (Dist(q, p) < Dist(e, p)) e = q;
                var ec = e.Cell;
                route = Bfs(m, cur, n => ArenaConst.Key(n) != ck &&
                    ExplosionSystem.Blast(m.Board, n.x, n.y, p.Range).Exists(v => v == ec), avoid, p.TpLock);
            }

            route ??= Bfs(m, cur, n => ArenaConst.Key(n) != ck && NextToCrate(m, n), avoid, p.TpLock);
            if (route == null && foes.Count > 0)
            {
                var ec = foes[0].Cell;
                route = Bfs(m, cur, n => Mathf.Abs(n.x - ec.x) + Mathf.Abs(n.y - ec.y) <= 1 && ArenaConst.Key(n) != ck, avoid, p.TpLock);
            }

            return Go(route);
        }

        private static bool TryBomb(Player p, Match m, Difficulty d, Vector2Int cur, float spd, List<Player> foes, HashSet<int> fl)
        {
            var cells = ExplosionSystem.Blast(m.Board, cur.x, cur.y, p.Range);
            int crates = cells.FindAll(v => m.Board.Cell(v) == 2).Count;
            var hit = foes.FindAll(q => cells.Contains(q.Cell));
            float val = crates + hit.Count * d.Aggr * 6;
            Dictionary<int, float> m2 = null;
            if (d.Trap && hit.Count > 0)
            {
                m2 = DangerMap(m, cur, p.Range);
                foreach (var q in hit)
                    if (Escape(m, q.Cell, m2, q.Speed, q.TpLock) == null) val += 12;
            }

            if (val <= 0 || !(Rng.Value < d.BombP * (val >= 12 ? 1.3f : 1f))) return false;
            m2 ??= DangerMap(m, cur, p.Range);
            var esc = d.Timed
                ? Escape(m, cur, m2, spd, p.TpLock)
                : Bfs(m, cur, n => !m2.ContainsKey(ArenaConst.Key(n)), n => fl.Contains(ArenaConst.Key(n)), p.TpLock);
            return esc != null && (d.Timed || esc.Count <= 6);
        }

        private static bool NextToCrate(Match m, Vector2Int n)
        {
            foreach (var d in ArenaConst.Dirs)
                if (m.Board.Cell(n.x + d.x, n.y + d.y) == 2) return true;
            return false;
        }

        private static int Sgn(int v) => v > 0 ? 1 : v < 0 ? -1 : 0;

        private static float Dist(Player a, Player b) => Mathf.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
