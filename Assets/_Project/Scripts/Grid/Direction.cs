using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Grid
{
    public enum Direction
    {
        None = 0,
        Up,
        Down,
        Left,
        Right,
    }

    public static class DirectionExtensions
    {
        /// <summary>Dört ana yön, sabit sırada (patlama yayılımı ve AI için deterministik).</summary>
        public static readonly IReadOnlyList<Direction> Cardinals = new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

        public static GridPosition ToOffset(this Direction direction) => direction switch
        {
            Direction.Up => new GridPosition(0, 1),
            Direction.Down => new GridPosition(0, -1),
            Direction.Left => new GridPosition(-1, 0),
            Direction.Right => new GridPosition(1, 0),
            _ => GridPosition.Zero,
        };

        public static Direction Opposite(this Direction direction) => direction switch
        {
            Direction.Up => Direction.Down,
            Direction.Down => Direction.Up,
            Direction.Left => Direction.Right,
            Direction.Right => Direction.Left,
            _ => Direction.None,
        };

        public static bool IsHorizontal(this Direction direction) => direction is Direction.Left or Direction.Right;

        /// <summary>Baskın eksene göre yön; ölü bölgenin altındaki girdi None döner.</summary>
        public static Direction FromVector(Vector2 v, float deadZone = 0.3f)
        {
            if (v.sqrMagnitude < deadZone * deadZone) return Direction.None;
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.y)) return v.x > 0 ? Direction.Right : Direction.Left;
            return v.y > 0 ? Direction.Up : Direction.Down;
        }
    }
}
