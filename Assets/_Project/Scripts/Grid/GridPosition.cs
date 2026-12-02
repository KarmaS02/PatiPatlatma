using System;
using UnityEngine;

namespace PatiPatlatma.Grid
{
    /// <summary>
    /// Mantıksal grid koordinatı. Değer tipi ve değişmez (immutable); float karşılaştırması yoktur.
    /// Dünya koordinatına dönüşüm yalnızca GridManager'da yapılır.
    /// </summary>
    [Serializable]
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public readonly int X;
        public readonly int Y;

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static GridPosition Zero => new(0, 0);

        public GridPosition Step(Direction direction) => this + direction.ToOffset();

        /// <summary>Manhattan mesafesi (grid üzerinde adım sayısı).</summary>
        public int DistanceTo(GridPosition other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

        public Vector2Int ToVector2Int() => new(X, Y);
        public Vector3Int ToVector3Int() => new(X, Y, 0);
        public static GridPosition From(Vector3Int v) => new(v.x, v.y);
        public static GridPosition From(Vector2Int v) => new(v.x, v.y);

        public static GridPosition operator +(GridPosition a, GridPosition b) => new(a.X + b.X, a.Y + b.Y);
        public static GridPosition operator -(GridPosition a, GridPosition b) => new(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(GridPosition a, GridPosition b) => a.Equals(b);
        public static bool operator !=(GridPosition a, GridPosition b) => !a.Equals(b);

        public bool Equals(GridPosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X},{Y})";
    }
}
