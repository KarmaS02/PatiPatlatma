using System.Collections.Generic;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Entities.Players
{
    /// <summary>
    /// Basılı tutulan yönleri basılma sırasıyla izler. En son basılan yön birincil,
    /// bir önceki ikincildir: oyuncu koridorda yukarı+sağ basılı tutarken duvara çarparsa
    /// ikincil yöne kayar → köşelerde takılma hissi olmaz. Saf C#; test edilebilir.
    /// </summary>
    public sealed class DirectionResolver
    {
        private const float Threshold = 0.4f;
        private readonly List<Direction> _held = new(4);

        public Direction Primary => _held.Count > 0 ? _held[^1] : Direction.None;
        public Direction Secondary => _held.Count > 1 ? _held[^2] : Direction.None;

        public void Update(Vector2 input)
        {
            Set(Direction.Right, input.x > Threshold);
            Set(Direction.Left, input.x < -Threshold);
            Set(Direction.Up, input.y > Threshold);
            Set(Direction.Down, input.y < -Threshold);
        }

        public void Clear() => _held.Clear();

        private void Set(Direction direction, bool pressed)
        {
            bool held = _held.Contains(direction);
            if (pressed && !held) _held.Add(direction);
            else if (!pressed && held) _held.Remove(direction);
        }
    }
}
