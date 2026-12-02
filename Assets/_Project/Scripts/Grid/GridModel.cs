using System;
using System.Collections.Generic;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Grid
{
    /// <summary>
    /// Oyunun tek doğruluk kaynağı olan mantıksal grid. Saf C# — MonoBehaviour değildir,
    /// bu yüzden EditMode testlerinde sahne kurmadan test edilebilir.
    /// Hareket/çarpışma fizikle değil, buradaki sorgularla yapılır.
    /// </summary>
    public sealed class GridModel
    {
        private readonly GridCell[,] _cells;

        public int Width { get; }
        public int Height { get; }

        /// <summary>Bir işgalci hücre değiştirdiğinde (eski, yeni).</summary>
        public event Action<IGridOccupant, GridPosition, GridPosition> OccupantMoved;

        public GridModel(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            _cells = new GridCell[width, height];
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                _cells[x, y] = new GridCell(new GridPosition(x, y));
        }

        public bool InBounds(GridPosition p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public GridCell GetCell(GridPosition p) =>
            InBounds(p) ? _cells[p.X, p.Y] : throw new ArgumentOutOfRangeException(nameof(p), $"{p} grid dışında.");

        public bool TryGetCell(GridPosition p, out GridCell cell)
        {
            cell = InBounds(p) ? _cells[p.X, p.Y] : null;
            return cell != null;
        }

        public IEnumerable<GridCell> AllCells()
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                yield return _cells[x, y];
        }

        public void SetSolidTerrain(GridPosition p, bool solid) => GetCell(p).IsSolidTerrain = solid;

        public bool IsWalkable(GridPosition p, IGridOccupant mover) =>
            TryGetCell(p, out var cell) && cell.IsWalkableFor(mover);

        public void Register(IGridOccupant occupant, GridPosition p)
        {
            if (occupant == null) throw new ArgumentNullException(nameof(occupant));
            GetCell(p).Add(occupant);
        }

        public void Unregister(IGridOccupant occupant, GridPosition p)
        {
            if (TryGetCell(p, out var cell))
            {
                cell.Remove(occupant);
                cell.ClearReservation(occupant);
            }
        }

        /// <summary>Hedef hücreyi hareket eden için ayırır; iki varlık aynı kareye aynı anda giremez.</summary>
        public bool TryReserve(GridPosition target, IGridOccupant mover) =>
            TryGetCell(target, out var cell) && cell.TryReserve(mover);

        public void ReleaseReservation(GridPosition target, IGridOccupant mover)
        {
            if (TryGetCell(target, out var cell)) cell.ClearReservation(mover);
        }

        /// <summary>İşgalciyi bir hücreden diğerine taşır ve hedefteki rezervasyonunu kaldırır.</summary>
        public void Move(IGridOccupant occupant, GridPosition from, GridPosition to)
        {
            var source = GetCell(from);
            var target = GetCell(to);
            if (!source.Remove(occupant))
                throw new InvalidOperationException($"{occupant} {from} hücresinde kayıtlı değil.");

            target.Add(occupant);
            target.ClearReservation(occupant);
            OccupantMoved?.Invoke(occupant, from, to);
        }

        /// <summary>Hücredeki belirli tipteki işgalcileri döndürür (ör. GetOccupants&lt;IExplodable&gt;).</summary>
        public IEnumerable<T> GetOccupants<T>(GridPosition p) where T : class
        {
            if (!TryGetCell(p, out var cell)) yield break;
            // Kopya üzerinde dolaş: çağıran döngü içinde nesne yok edebilir.
            foreach (var occupant in new List<IGridOccupant>(cell.Occupants))
                if (occupant is T typed) yield return typed;
        }
    }
}
