using System;
using System.Collections.Generic;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using PatiPatlatma.Utils;
using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// Patlamaların sahnedeki yüzü: isteği <see cref="ExplosionProcessor"/>'a verir, alev görsellerini havuzdan çıkarır
    /// ve alev sürdüğü sürece hücredeki canlılara etkiyi uygular. AI için "bu hücre yanıyor mu?" sorgusunu da sunar.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class ExplosionService : MonoBehaviour
    {
        [SerializeField] private FlameSpriteLibrary flames;
        [SerializeField, Min(0.1f)] private float flameDuration = 0.6f;
        [SerializeField] private int flameSortingOrder = 5;

        private readonly Dictionary<GridPosition, BurningCell> _burning = new();
        private readonly List<GridPosition> _expired = new();
        private readonly List<IGridOccupant> _occupantBuffer = new();

        private GridManager _grid;
        private ExplosionProcessor _processor;
        private ObjectPool<FlameView> _flamePool;
        private Transform _flameContainer;

        /// <summary>Her patlama işlendiğinde (ses, kamera sarsıntısı, skor için).</summary>
        public event Action<ExplosionRequest, IReadOnlyList<ExplosionCell>> Exploded;

        public IEnumerable<GridPosition> BurningCells => _burning.Keys;

        public void Configure(FlameSpriteLibrary library) => flames = library;

        private void Awake()
        {
            _grid = ServiceLocator.Get<GridManager>();
            _processor = new ExplosionProcessor(_grid.Model);
            _processor.Exploded += OnExploded;

            _flameContainer = new GameObject("Flames").transform;
            _flameContainer.SetParent(transform, false);
            _flamePool = new ObjectPool<FlameView>(CreateFlame,
                f => f.gameObject.SetActive(true),
                f => f.gameObject.SetActive(false),
                prewarm: 24);

            ServiceLocator.Register(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        public void RequestExplosion(ExplosionRequest request)
        {
            _processor.Enqueue(request);
            _processor.Flush();
        }

        public bool IsBurning(GridPosition cell) => _burning.ContainsKey(cell);

        private void OnExploded(ExplosionRequest request, IReadOnlyList<ExplosionCell> cells)
        {
            float until = Time.time + flameDuration;
            foreach (var cell in cells)
            {
                _burning[cell.Position] = new BurningCell(request, until);
                SpawnFlame(cell, request.Effect.Visual);
            }

            ApplyBurningEffects(); // ilk vuruş aynı karede
            Exploded?.Invoke(request, cells);
        }

        private void Update()
        {
            ApplyBurningEffects();
        }

        private void ApplyBurningEffects()
        {
            _expired.Clear();
            foreach (var pair in _burning)
            {
                if (Time.time >= pair.Value.Until)
                {
                    _expired.Add(pair.Key);
                    continue;
                }

                var request = pair.Value.Request;
                _occupantBuffer.Clear();
                _occupantBuffer.AddRange(_grid.Model.GetCell(pair.Key).Occupants);
                foreach (var occupant in _occupantBuffer)
                    request.Effect.ApplyTo(occupant, request.Origin, request.Source);
            }

            foreach (var cell in _expired) _burning.Remove(cell);
        }

        private void SpawnFlame(ExplosionCell cell, ExplosionVisual visual)
        {
            if (flames == null) return;
            var frames = flames.GetFrames(visual, cell.Segment);
            var view = _flamePool.Get();
            view.Play(_grid.CellToWorld(cell.Position), cell.Direction, frames, flameDuration, flameSortingOrder, _flamePool.Release);
        }

        private FlameView CreateFlame()
        {
            var go = new GameObject("Flame", typeof(SpriteRenderer), typeof(FlameView));
            go.transform.SetParent(_flameContainer, false);
            return go.GetComponent<FlameView>();
        }

        private readonly struct BurningCell
        {
            public readonly ExplosionRequest Request;
            public readonly float Until;

            public BurningCell(ExplosionRequest request, float until)
            {
                Request = request;
                Until = until;
            }
        }
    }
}
