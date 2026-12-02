using System.Collections.Generic;
using System.Linq;
using PatiPatlatma.Grid;

namespace PatiPatlatma.Bombs.Patterns
{
    /// <summary>
    /// Klasik artı şeklinde patlama. Her kolda: statik duvarda durur (o hücre dahil değil);
    /// patlamayı engelleyen bir nesneye ulaşırsa o hücreyi vurur ve durur.
    /// Alt sınıflar <see cref="CanPassThrough"/> ile engelleri delme davranışını değiştirir (Template Method).
    /// </summary>
    public class CrossPattern : IExplosionPattern
    {
        public IReadOnlyList<ExplosionCell> GetCells(GridModel grid, GridPosition origin, int range)
        {
            var cells = new List<ExplosionCell>();
            if (!grid.InBounds(origin)) return cells;

            cells.Add(new ExplosionCell(origin, ExplosionSegment.Center, Direction.None));

            foreach (var direction in DirectionExtensions.Cardinals)
            {
                int armStart = cells.Count;
                int blockersPassed = 0;
                var current = origin;

                for (int step = 1; step <= range; step++)
                {
                    current = current.Step(direction);
                    if (!grid.TryGetCell(current, out var cell) || cell.IsSolidTerrain) break;

                    cells.Add(new ExplosionCell(current, ExplosionSegment.Arm, direction));

                    bool blocked = cell.Occupants.Any(o => o.BlocksExplosion);
                    if (blocked && !CanPassThrough(blockersPassed++)) break;
                }

                // Kolun son hücresi "uç" görselini alır.
                if (cells.Count > armStart)
                {
                    int last = cells.Count - 1;
                    cells[last] = new ExplosionCell(cells[last].Position, ExplosionSegment.End, direction);
                }
            }

            return cells;
        }

        /// <summary>Bu kolda şimdiye kadar <paramref name="blockersAlreadyPassed"/> engel delindiyse, bir sonrakini de delebilir mi?</summary>
        protected virtual bool CanPassThrough(int blockersAlreadyPassed) => false;
    }
}
