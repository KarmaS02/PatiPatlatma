using System;
using System.Collections.Generic;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Entities.Enemies
{
    /// <summary>
    /// EnemyData → sahnedeki düşman (Factory). Kopyayı pasif oluşturur, veriyi verir, konumlandırır ve sonra etkinleştirir;
    /// böylece Awake her zaman yapılandırılmış bir düşman görür. Canlı düşmanları sayar (kazanma koşulu — Faz 5).
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class EnemyFactory : MonoBehaviour
    {
        private readonly List<Enemy> _alive = new();
        private GridManager _grid;

        public IReadOnlyList<Enemy> Alive => _alive;

        /// <summary>Bölümdeki son düşman bayıldığında.</summary>
        public event Action AllEnemiesDefeated;
        public event Action<Enemy> EnemyDied;

        private void Awake()
        {
            _grid = ServiceLocator.Get<GridManager>();
            ServiceLocator.Register(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        public Enemy Spawn(EnemyData data, GridPosition cell, Transform parent = null)
        {
            if (data == null || data.Prefab == null) throw new ArgumentException("EnemyData ya da prefab'ı eksik.", nameof(data));

            var prefab = data.Prefab;
            bool wasActive = prefab.gameObject.activeSelf;
            prefab.gameObject.SetActive(false);
            var enemy = Instantiate(prefab, _grid.CellToWorld(cell), Quaternion.identity, parent != null ? parent : transform);
            prefab.gameObject.SetActive(wasActive);

            enemy.name = $"{data.name} {cell}";
            enemy.Configure(data);
            enemy.Died += OnEnemyDied;
            _alive.Add(enemy);
            enemy.gameObject.SetActive(true);
            return enemy;
        }

        private void OnEnemyDied(Character character)
        {
            var enemy = (Enemy)character;
            enemy.Died -= OnEnemyDied;
            _alive.Remove(enemy);
            EnemyDied?.Invoke(enemy);
            if (_alive.Count == 0) AllEnemiesDefeated?.Invoke();
        }
    }
}
