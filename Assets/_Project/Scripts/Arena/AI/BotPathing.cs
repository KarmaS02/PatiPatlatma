using System;
using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.AI
{
    /// <summary>
    /// Botun tehlike haritası ve yol arama yardımcıları (referans: dangerMap, unsafe, walk, nbrs, bfs, escape).
    /// Harita: hücre anahtarı → patlama zamanı (pozitif) ya da süren alevin kalan süresi (negatif).
    /// </summary>
    public static class BotPathing
    {
        private sealed class Threat
        {
            public int C, R;
            public float T;
            public List<Vector2Int> Cells;
        }

        public static Dictionary<int, float> DangerMap(Match m, Vector2Int? extraCell = null, int extraRange = 0)
        {
            var list = new List<Threat>();
            foreach (var b in m.Bombs)
                list.Add(new Threat { C = b.C, R = b.R, T = b.T, Cells = ExplosionSystem.Blast(m.Board, b.C, b.R, b.Range) });
            if (extraCell is { } e)
                list.Add(new Threat { C = e.x, R = e.y, T = ArenaConst.Fuse, Cells = ExplosionSystem.Blast(m.Board, e.x, e.y, extraRange) });

            // Zincir: A'nın alevi B'ye değiyorsa B en geç A ile patlar.
            bool ch = true;
            for (int it = 0; ch && it < 8; it++)
            {
                ch = false;
                foreach (var a in list)
                foreach (var b in list)
                    if (b != a && b.T > a.T && a.Cells.Exists(v => v.x == b.C && v.y == b.R)) { b.T = a.T; ch = true; }
            }

            var map = new Dictionary<int, float>();
            foreach (var a in list)
            foreach (var v in a.Cells)
            {
                int k = ArenaConst.Key(v);
                if (!map.TryGetValue(k, out float old) || old > a.T) map[k] = a.T;
            }

            foreach (var f in m.Flames) map[ArenaConst.Key(f.C, f.R)] = -f.T;
            if (m.RoundT >= m.Rules.Time - 2)
                for (int i = 0; i < m.Spiral.Count && i < 14; i++) map[ArenaConst.Key(m.Spiral[i])] = -9;
            return map;
        }

        public static bool Unsafe(Dictionary<int, float> map, int k, float t)
        {
            if (!map.TryGetValue(k, out float v)) return false;
            if (v < 0) return t < -v + .05f;
            return t > v - .3f && t < v + ArenaConst.FlameTime + .1f;
        }

        public static bool Walk(Match m, Vector2Int n) => m.Board.Cell(n) == 0 && m.BombAt(n.x, n.y) == null;

        public static List<Vector2Int> Neighbours(Match m, Vector2Int c, int? lockKey)
        {
            var o = new List<Vector2Int>(5);
            foreach (var d in ArenaConst.Dirs) o.Add(c + d);
            if (m.Board.TryTunnel(c.x, c.y, out var tp) && lockKey != ArenaConst.Key(c)) o.Add(tp);
            return o;
        }

        private static List<Vector2Int> Trace(Dictionary<int, Vector2Int?> seen, Vector2Int end)
        {
            var path = new List<Vector2Int> { end };
            var c = seen[ArenaConst.Key(end)];
            while (c != null)
            {
                path.Insert(0, c.Value);
                c = seen[ArenaConst.Key(c.Value)];
            }
            return path;
        }

        /// <summary>Genişlik öncelikli arama; komşu sırası karıştırılır. Sınır aşılırsa null.</summary>
        public static List<Vector2Int> Bfs(Match m, Vector2Int start, Func<Vector2Int, bool> goal,
            Func<Vector2Int, bool> avoid, int? lockKey, int limit = 260)
        {
            var seen = new Dictionary<int, Vector2Int?> { [ArenaConst.Key(start)] = null };
            var q = new Queue<Vector2Int>();
            q.Enqueue(start);
            bool first = true;
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                if (goal(cur)) return Trace(seen, cur);
                if (seen.Count > limit) break;
                var ns = Neighbours(m, cur, first ? lockKey : null);
                first = false;
                Rng.Shuffle(ns);
                foreach (var n in ns)
                {
                    int kk = ArenaConst.Key(n);
                    if (seen.ContainsKey(kk) || !Walk(m, n) || avoid(n)) continue;
                    seen[kk] = cur;
                    q.Enqueue(n);
                }
            }
            return null;
        }

        /// <summary>Zamanlı kaçış: her adımda o hücreye varış anında alev olmayacak yollardan tehlikesiz hücre arar.</summary>
        public static List<Vector2Int> Escape(Match m, Vector2Int start, Dictionary<int, float> map, float spd, int? lockKey)
        {
            if (!map.ContainsKey(ArenaConst.Key(start))) return new List<Vector2Int> { start };
            var seen = new Dictionary<int, Vector2Int?> { [ArenaConst.Key(start)] = null };
            var q = new Queue<(Vector2Int cell, int steps)>();
            q.Enqueue((start, 0));
            bool first = true;
            while (q.Count > 0)
            {
                var (cur, st) = q.Dequeue();
                if (!map.ContainsKey(ArenaConst.Key(cur))) return Trace(seen, cur);
                bool isStart = first;
                first = false;
                if (st > 9) continue;
                foreach (var n in Neighbours(m, cur, isStart ? lockKey : null))
                {
                    int kk = ArenaConst.Key(n);
                    float tn = (st + 1) / spd + .12f;
                    if (seen.ContainsKey(kk) || !Walk(m, n) || Unsafe(map, kk, tn) || Unsafe(map, kk, tn + .45f / spd)) continue;
                    seen[kk] = cur;
                    q.Enqueue((n, st + 1));
                }
            }
            return null;
        }
    }
}
