using System.Collections.Generic;
using PatiPatlatma.Grid;

namespace PatiPatlatma.Bombs.Patterns
{
    /// <summary>
    /// Patlamanın hangi hücrelere yayılacağını belirleyen strateji. Raycast değil grid adımlaması kullanır:
    /// sıra bağımsız ve fizik olmadan test edilebilir.
    /// </summary>
    public interface IExplosionPattern
    {
        IReadOnlyList<ExplosionCell> GetCells(GridModel grid, GridPosition origin, int range);
    }
}
