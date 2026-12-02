using System.Collections.Generic;
using PatiPatlatma.Grid;

namespace PatiPatlatma.Entities.Enemies.AI
{
    /// <summary>
    /// Tehlikeli hücre haritası: şu an yanan hücreler ve kurulu bombaların patlayınca yakacağı hücreler.
    /// AI "buraya girersem ölür müyüm?" sorusunu buradan cevaplar. Saf veri; doldurma işini <see cref="AIService"/> yapar.
    /// </summary>
    public sealed class DangerMap
    {
        private readonly HashSet<GridPosition> _burning = new();
        private readonly HashSet<GridPosition> _threatened = new();

        public void Clear()
        {
            _burning.Clear();
            _threatened.Clear();
        }

        public void AddBurning(IEnumerable<GridPosition> cells)
        {
            foreach (var c in cells) _burning.Add(c);
        }

        public void AddThreat(IEnumerable<GridPosition> cells)
        {
            foreach (var c in cells) _threatened.Add(c);
        }

        /// <summary>Şu an alev var: girmek kesin ölüm.</summary>
        public bool IsBurning(GridPosition cell) => _burning.Contains(cell);

        /// <summary>Bir bombanın patlama alanında: şimdilik güvenli ama yakında değil.</summary>
        public bool IsThreatened(GridPosition cell) => _threatened.Contains(cell);

        public bool IsDangerous(GridPosition cell) => IsBurning(cell) || IsThreatened(cell);
    }
}
