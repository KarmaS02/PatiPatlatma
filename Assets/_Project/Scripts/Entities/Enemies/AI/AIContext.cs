using System;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Entities.Enemies.AI
{
    /// <summary>
    /// Stratejilerin dünyayı gördüğü pencere: grid, hedef (oyuncu), tehlike haritası ve rastgelelik kaynağı.
    /// Stratejiler sahneye değil yalnızca buna bağlıdır; bu sayede EditMode'da sahte bir bağlamla test edilirler.
    /// Tehlike haritası tembel kurulur: geçersiz kılındıktan sonra ilk okumada yeniden doldurulur.
    /// </summary>
    public sealed class AIContext
    {
        private readonly Action<DangerMap> _dangerSource;
        private readonly DangerMap _danger = new();
        private bool _dangerDirty = true;

        public GridModel Grid { get; }
        public Random Random { get; }

        /// <summary>Takip edilecek hedef; oyuncu ölüyse null.</summary>
        public IGridOccupant Target { get; set; }

        public AIContext(GridModel grid, Random random, Action<DangerMap> dangerSource = null)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Random = random ?? new Random();
            _dangerSource = dangerSource;
        }

        public DangerMap Danger
        {
            get
            {
                if (_dangerDirty && _dangerSource != null)
                {
                    _danger.Clear();
                    _dangerSource(_danger);
                }

                _dangerDirty = false;
                return _danger;
            }
        }

        /// <summary>Yeni bomba kurulduğunda ya da her karede çağrılır.</summary>
        public void InvalidateDanger() => _dangerDirty = true;
    }
}
