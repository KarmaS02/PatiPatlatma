using System.Collections.Generic;
using System.Linq;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Entities;
using PatiPatlatma.Grid;
using PatiPatlatma.Utils;
using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// BombData → sahnede kurulmuş bomba. Oluşturma bilgisini (prefab, havuz, konumlandırma) tek yerde tutar;
    /// Player ve ileride BomberEnemy yalnızca <see cref="TrySpawn"/> çağırır (Factory + Object Pool).
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class BombFactory : MonoBehaviour
    {
        private readonly Dictionary<BombData, ObjectPool<Bomb>> _pools = new();
        private readonly HashSet<Bomb> _active = new();
        private GridManager _grid;

        /// <summary>Sahnedeki kurulu bombalar (AI tehlike haritası okur).</summary>
        public IReadOnlyCollection<Bomb> ActiveBombs => _active;

        /// <summary>Bir bomba kurulduğunda (oyuncu ya da düşman); ses/efekt dinleyicileri için.</summary>
        public event System.Action<Bomb> BombSpawned;

        private void Awake()
        {
            _grid = ServiceLocator.Get<GridManager>();
            ServiceLocator.Register(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        public bool HasBombAt(GridPosition cell) => _grid.Model.GetOccupants<Bomb>(cell).Any();

        public bool TrySpawn(BombData data, GridPosition cell, Character owner, int range, out Bomb bomb)
        {
            bomb = null;
            if (data == null || data.Prefab == null || HasBombAt(cell) || !_grid.Model.InBounds(cell)) return false;

            var pool = GetPool(data);
            bomb = pool.Get();
            bomb.transform.position = _grid.CellToWorld(cell); // OnEnable bu konumdan hücreye kaydolur
            bomb.gameObject.SetActive(true);
            bomb.Arm(data, owner, range);
            _active.Add(bomb);
            bomb.Finished += b => _active.Remove(b);
            bomb.Finished += pool.Release;
            BombSpawned?.Invoke(bomb);
            return true;
        }

        private ObjectPool<Bomb> GetPool(BombData data)
        {
            if (_pools.TryGetValue(data, out var pool)) return pool;

            pool = new ObjectPool<Bomb>(
                () => CreateInactive(data.Prefab),
                onGet: null, // konum ayarlanmadan etkinleşmesin diye TrySpawn etkinleştirir
                onRelease: b => b.gameObject.SetActive(false));
            _pools.Add(data, pool);
            return pool;
        }

        private Bomb CreateInactive(Bomb prefab)
        {
            // Prefab'ı geçici olarak pasif yapıp kopyalamak, kopyanın yanlış konumda OnEnable çalıştırmasını önler.
            bool wasActive = prefab.gameObject.activeSelf;
            prefab.gameObject.SetActive(false);
            var bomb = Instantiate(prefab, transform);
            prefab.gameObject.SetActive(wasActive);
            return bomb;
        }
    }
}
