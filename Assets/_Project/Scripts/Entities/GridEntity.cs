using PatiPatlatma.Core.Services;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Entities
{
    /// <summary>
    /// Grid'de yaşayan her varlığın soyut tabanı. Etkinleşince bulunduğu hücreye kaydolur,
    /// devre dışı kalınca kaydını siler. Konum yalnızca <see cref="MoveRegistration"/> ile değişir (encapsulation).
    /// </summary>
    public abstract class GridEntity : MonoBehaviour, IGridOccupant
    {
        private bool _registered;

        public GridPosition Position { get; private set; }
        protected GridManager Grid { get; private set; }

        public abstract bool BlocksExplosion { get; }
        public abstract bool BlocksMovementFor(IGridOccupant mover);

        protected virtual void OnEnable()
        {
            if (Grid == null)
            {
                if (!ServiceLocator.TryGet(out GridManager grid))
                {
                    Debug.LogError($"{name}: sahnede GridManager yok.", this);
                    return;
                }

                Grid = grid;
            }

            Position = Grid.WorldToCell(transform.position);
            transform.position = Grid.CellToWorld(Position);
            Grid.Model.Register(this, Position);
            _registered = true;
        }

        protected virtual void OnDisable()
        {
            if (!_registered || Grid == null) return;
            Grid.Model.Unregister(this, Position);
            _registered = false;
        }

        /// <summary>Mantıksal konumu bir sonraki hücreye taşır (görsel hareketten bağımsız).</summary>
        internal void MoveRegistration(GridPosition to)
        {
            if (!_registered) return;
            Grid.Model.Move(this, Position, to);
            Position = to;
        }

        /// <summary>Işınlama (portal, yeniden doğma): görsel ve mantıksal konumu birlikte değiştirir.</summary>
        public void Teleport(GridPosition to)
        {
            OnBeforeTeleport();
            if (_registered) MoveRegistration(to);
            else Position = to;
            transform.position = Grid.CellToWorld(to);
        }

        /// <summary>Kanca: hareketli varlıklar yarım kalan adımlarını iptal eder.</summary>
        protected virtual void OnBeforeTeleport() { }

        public override string ToString() => $"{name}@{Position}";
    }
}
