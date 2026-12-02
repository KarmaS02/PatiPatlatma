using System;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Entities;
using UnityEngine;

namespace PatiPatlatma.Grid
{
    /// <summary>
    /// Hücreden hücreye fiziksiz hareket (Character'a composition ile eklenir).
    /// Akış: hedef hücre rezerve edilir → görsel olarak kaydırılır → yolun yarısında mantıksal kayıt
    /// yeni hücreye geçer → varışta kalan ilerleme bir sonraki adıma aktarılır (sürekli yürüyüşte takılma olmaz).
    /// </summary>
    [DefaultExecutionOrder(-100)] // adımı karakterin kararından önce bitir: aynı karede devam edilebilsin
    [RequireComponent(typeof(GridEntity))]
    public sealed class GridMover : MonoBehaviour
    {
        private GridEntity _entity;
        private GridManager _grid;

        private GridPosition _from;
        private GridPosition _to;
        private float _progress;      // 0..1 mevcut adım
        private bool _committed;      // mantıksal konum hedefe geçti mi
        private float _carryOver;     // önceki adımdan artan ilerleme
        private int _completedFrame = -1;

        /// <summary>Saniyedeki hücre sayısı; sahibi (Character) her karede günceller.</summary>
        public float CellsPerSecond { get; set; } = 4f;

        public bool IsMoving { get; private set; }

        /// <summary>Şu an bu hücreye doğru mu yürüyor? (Kapı gibi tetikleyiciler varışı beklemek için kullanır.)</summary>
        public bool IsMovingTo(GridPosition cell) => IsMoving && _to == cell;
        public Direction CurrentDirection { get; private set; }

        public event Action<Direction> MoveStarted;
        public event Action<GridPosition> StepCompleted;

        private void Awake() => _entity = GetComponent<GridEntity>();

        private GridManager Grid => _grid != null ? _grid : (_grid = ServiceLocator.Get<GridManager>());

        /// <summary>Hareket halinde değilse ve hedef yürünebilirse yeni bir adım başlatır.</summary>
        public bool TryMove(Direction direction)
        {
            if (IsMoving || direction == Direction.None) return false;

            var target = _entity.Position.Step(direction);
            if (!Grid.Model.TryReserve(target, _entity))
            {
                _carryOver = 0f;
                return false;
            }

            _from = _entity.Position;
            _to = target;
            // Artık ilerleme yalnızca aynı karede devam ediliyorsa kullanılır (kesintisiz yürüyüş).
            _progress = Time.frameCount == _completedFrame ? Mathf.Clamp01(_carryOver) : 0f;
            _carryOver = 0f;
            _committed = false;
            IsMoving = true;
            CurrentDirection = direction;
            MoveStarted?.Invoke(direction);
            return true;
        }

        /// <summary>Adımı iptal eder (ör. donma, ölüm): varlık en yakın hücreye oturur.</summary>
        public void Stop()
        {
            if (!IsMoving) return;
            if (!_committed) Grid.Model.ReleaseReservation(_to, _entity);
            IsMoving = false;
            _carryOver = 0f;
            transform.position = Grid.CellToWorld(_entity.Position);
        }

        private void Update()
        {
            if (!IsMoving) return;

            _progress += CellsPerSecond * Time.deltaTime;

            if (!_committed && _progress >= 0.5f)
            {
                _entity.MoveRegistration(_to);
                _committed = true;
            }

            if (_progress >= 1f)
            {
                _carryOver = _progress - 1f;
                _completedFrame = Time.frameCount;
                IsMoving = false;
                transform.position = Grid.CellToWorld(_to);
                StepCompleted?.Invoke(_to);
                return;
            }

            transform.position = Vector3.Lerp(Grid.CellToWorld(_from), Grid.CellToWorld(_to), _progress);
        }

        private void OnDisable()
        {
            if (IsMoving && !_committed && _grid != null) _grid.Model.ReleaseReservation(_to, _entity);
            IsMoving = false;
        }
    }
}
