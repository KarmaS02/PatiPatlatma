using System;
using System.Collections.Generic;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// Patlama isteklerini KUYRUKLA işler (rekürsiyon yok → zincirleme patlamada stack taşması ve çift patlama olmaz).
    /// Bir patlamanın vurduğu bomba yeni istek eklerse, aynı Flush çağrısı içinde sırası gelince işlenir.
    /// Saf C#: Unity'siz test edilebilir; görsel ve süreli hasar ExplosionService'tedir.
    /// </summary>
    public sealed class ExplosionProcessor
    {
        private readonly Queue<ExplosionRequest> _queue = new();
        private readonly GridModel _grid;
        private bool _flushing;

        /// <summary>Her patlamanın hücreleri belirlendiğinde (görsel ve alev kaydı için).</summary>
        public event Action<ExplosionRequest, IReadOnlyList<ExplosionCell>> Exploded;

        public ExplosionProcessor(GridModel grid) => _grid = grid ?? throw new ArgumentNullException(nameof(grid));

        public int Pending => _queue.Count;

        public void Enqueue(ExplosionRequest request) => _queue.Enqueue(request);

        /// <summary>Kuyruk boşalana kadar işler. Zincir sırasında iç içe çağrılırsa dıştaki döngü devam eder.</summary>
        public void Flush()
        {
            if (_flushing) return;
            _flushing = true;
            try
            {
                while (_queue.Count > 0) Process(_queue.Dequeue());
            }
            finally
            {
                _flushing = false;
            }
        }

        private void Process(ExplosionRequest request)
        {
            // Hücreler, kimse vurulmadan ÖNCE hesaplanır: zincirlenen bomba kaldırılsa bile bu patlamanın şekli değişmez.
            var cells = request.Pattern.GetCells(_grid, request.Origin, request.Range);
            foreach (var cell in cells)
            {
                var context = new ExplosionContext(cell.Position, request.Origin, request.Source);
                foreach (var explodable in _grid.GetOccupants<IExplodable>(cell.Position))
                {
                    if (ReferenceEquals(explodable, request.Source)) continue; // bomba kendi patlamasına tepki vermez
                    explodable.OnExplosionHit(context);
                }
            }

            Exploded?.Invoke(request, cells);
        }
    }
}
