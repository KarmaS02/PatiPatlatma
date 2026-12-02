using System.Linq;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Grid;
using PatiPatlatma.Utils;
using UnityEngine;

namespace PatiPatlatma.PowerUps
{
    /// <summary>
    /// PowerUpData → yerdeki power-up (Factory + Object Pool). Tek bir genel prefab kullanılır;
    /// tipi verisi ve ikonu belirler, yani yeni power-up eklemek yeni prefab gerektirmez.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class PowerUpFactory : MonoBehaviour
    {
        [SerializeField] private PowerUp prefab;

        private ObjectPool<PowerUp> _pool;
        private GridManager _grid;

        public void Configure(PowerUp powerUpPrefab) => prefab = powerUpPrefab;

        private void Awake()
        {
            _grid = ServiceLocator.Get<GridManager>();
            _pool = new ObjectPool<PowerUp>(CreateInactive, onGet: null, onRelease: p => p.gameObject.SetActive(false));
            ServiceLocator.Register(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        public bool HasPowerUpAt(GridPosition cell) => _grid.Model.GetOccupants<PowerUp>(cell).Any();

        public PowerUp Spawn(PowerUpData data, GridPosition cell)
        {
            if (data == null || prefab == null || !_grid.Model.InBounds(cell) || HasPowerUpAt(cell)) return null;

            var powerUp = _pool.Get();
            powerUp.transform.position = _grid.CellToWorld(cell);
            powerUp.gameObject.SetActive(true);
            powerUp.Setup(data);
            powerUp.Released += _pool.Release;
            return powerUp;
        }

        private PowerUp CreateInactive()
        {
            bool wasActive = prefab.gameObject.activeSelf;
            prefab.gameObject.SetActive(false);
            var instance = Instantiate(prefab, transform);
            prefab.gameObject.SetActive(wasActive);
            return instance;
        }
    }
}
