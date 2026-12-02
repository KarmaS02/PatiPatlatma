using System;
using System.Collections.Generic;
using PatiPatlatma.Data;

namespace PatiPatlatma.Entities.Players
{
    /// <summary>
    /// Oyuncunun bomba çantası: hangi tipler var, hangisi seçili, aynı anda kaç tane sahada olabilir.
    /// Kapasite PlayerStats'tan canlı okunur (power-up alınca hemen etkili). Saf C#; test edilebilir.
    /// </summary>
    public sealed class BombInventory
    {
        private readonly List<BombData> _types;
        private readonly Func<int> _capacity;
        private int _index;

        public int ActiveCount { get; private set; }
        public int Capacity => _capacity();
        public BombData Current => _types.Count > 0 ? _types[_index] : null;
        public IReadOnlyList<BombData> Types => _types;
        public bool CanPlace => Current != null && ActiveCount < Capacity;

        public event Action<BombData> CurrentChanged;
        public event Action<int, int> CountChanged; // (aktif, kapasite)

        public BombInventory(IEnumerable<BombData> types, Func<int> capacity)
        {
            _types = new List<BombData>();
            if (types != null)
                foreach (var t in types)
                    if (t != null) _types.Add(t);
            _capacity = capacity ?? throw new ArgumentNullException(nameof(capacity));
        }

        public void Cycle()
        {
            if (_types.Count <= 1) return;
            _index = (_index + 1) % _types.Count;
            CurrentChanged?.Invoke(Current);
        }

        public void NotifyPlaced()
        {
            ActiveCount++;
            CountChanged?.Invoke(ActiveCount, Capacity);
        }

        public void NotifyFinished()
        {
            if (ActiveCount == 0) return;
            ActiveCount--;
            CountChanged?.Invoke(ActiveCount, Capacity);
        }

        /// <summary>Seviye ayarı izin verdiği tipleri kısıtlar (Faz 3 LevelData.allowedBombTypes).</summary>
        public void Unlock(BombData type)
        {
            if (type == null || _types.Contains(type)) return;
            _types.Add(type);
        }
    }
}
