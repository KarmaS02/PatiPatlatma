using System.Collections.Generic;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Grid
{
    /// <summary>
    /// Tek bir hücrenin durumu: statik arazi (Tilemap duvarı), içindeki işgalciler ve hareket rezervasyonu.
    /// Değiştirici metotlar internal: hücreyi yalnızca GridModel değiştirebilir (encapsulation).
    /// </summary>
    public sealed class GridCell
    {
        private readonly List<IGridOccupant> _occupants = new();

        public GridPosition Position { get; }

        /// <summary>Kırılmaz statik arazi (Tilemap'teki duvar karoları).</summary>
        public bool IsSolidTerrain { get; internal set; }

        /// <summary>Bu hücreye doğru hareket etmekte olan işgalci (yoksa null).</summary>
        public IGridOccupant ReservedBy { get; private set; }

        public IReadOnlyList<IGridOccupant> Occupants => _occupants;

        internal GridCell(GridPosition position) => Position = position;

        public bool IsWalkableFor(IGridOccupant mover)
        {
            if (IsSolidTerrain) return false;
            if (ReservedBy != null && !ReferenceEquals(ReservedBy, mover)) return false;

            foreach (var occupant in _occupants)
            {
                if (ReferenceEquals(occupant, mover)) continue;
                if (occupant.BlocksMovementFor(mover)) return false;
            }

            return true;
        }

        public bool Contains(IGridOccupant occupant) => _occupants.Contains(occupant);

        internal void Add(IGridOccupant occupant)
        {
            if (!_occupants.Contains(occupant)) _occupants.Add(occupant);
        }

        internal bool Remove(IGridOccupant occupant) => _occupants.Remove(occupant);

        internal bool TryReserve(IGridOccupant mover)
        {
            if (!IsWalkableFor(mover)) return false;
            ReservedBy = mover;
            return true;
        }

        internal void ClearReservation(IGridOccupant mover)
        {
            if (ReferenceEquals(ReservedBy, mover)) ReservedBy = null;
        }
    }
}
