using System;
using System.Collections.Generic;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Grid
{
    /// <summary>
    /// Grid üzerinde genişlik-öncelikli arama (BFS). Tüm kenar maliyetleri eşit olduğu için BFS en kısa yolu bulur;
    /// A*'a gerek yoktur. Saf C#: Unity'ye bağlı değildir, EditMode'da test edilir.
    /// Komşu sırası sabittir (Up, Down, Left, Right), böylece eşit uzunluktaki yollar arasında sonuç deterministiktir.
    /// </summary>
    public static class Pathfinding
    {
        /// <summary>
        /// <paramref name="from"/>'dan hedef koşulunu sağlayan EN YAKIN hücreye yolu bulur.
        /// Dönen yol başlangıcı içermez, hedefi içerir; başlangıç zaten hedefse boş liste, ulaşılamazsa null.
        /// </summary>
        /// <param name="mover">Yürünebilirlik kimin için soruluyor (ör. kendi bombasından çıkabilen sahip).</param>
        /// <param name="avoid">Hiç girilmeyecek hücreler (ör. yanan hücreler). Başlangıç hücresine uygulanmaz.</param>
        /// <param name="maxDepth">Arama derinliği sınırı (uzak hedefler için CPU koruması).</param>
        public static List<GridPosition> FindNearest(GridModel grid, GridPosition from, IGridOccupant mover,
            Func<GridPosition, bool> isGoal, Func<GridPosition, bool> avoid = null, int maxDepth = int.MaxValue)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (isGoal(from)) return new List<GridPosition>();

            var cameFrom = new Dictionary<GridPosition, GridPosition>();
            var depth = new Dictionary<GridPosition, int> { [from] = 0 };
            var frontier = new Queue<GridPosition>();
            frontier.Enqueue(from);

            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();
                int d = depth[current];
                if (d >= maxDepth) continue;

                foreach (var dir in DirectionExtensions.Cardinals)
                {
                    var next = current.Step(dir);
                    if (depth.ContainsKey(next) || !grid.IsWalkable(next, mover)) continue;
                    if (avoid != null && avoid(next)) continue;

                    depth[next] = d + 1;
                    cameFrom[next] = current;
                    if (isGoal(next)) return Reconstruct(cameFrom, from, next);
                    frontier.Enqueue(next);
                }
            }

            return null;
        }

        /// <summary>Belirli bir hücreye en kısa yol.</summary>
        public static List<GridPosition> FindPath(GridModel grid, GridPosition from, GridPosition to, IGridOccupant mover,
            Func<GridPosition, bool> avoid = null, int maxDepth = int.MaxValue) =>
            FindNearest(grid, from, mover, p => p == to, avoid, maxDepth);

        /// <summary>Yolun ilk adımının yönü; yol yoksa ya da boşsa None.</summary>
        public static Direction FirstStep(GridPosition from, IReadOnlyList<GridPosition> path)
        {
            if (path == null || path.Count == 0) return Direction.None;
            var delta = path[0] - from;
            foreach (var dir in DirectionExtensions.Cardinals)
                if (dir.ToOffset() == delta) return dir;
            return Direction.None;
        }

        private static List<GridPosition> Reconstruct(Dictionary<GridPosition, GridPosition> cameFrom, GridPosition start, GridPosition end)
        {
            var path = new List<GridPosition>();
            for (var p = end; p != start; p = cameFrom[p]) path.Add(p);
            path.Reverse();
            return path;
        }
    }
}
