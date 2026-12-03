using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PatiPatlatma.Arena.Input
{
    /// <summary>
    /// Yerel oyuncu girdisi (referans: humanInput + KM). 0: WASD + Boşluk, 1: yön tuşları + Enter.
    /// Aynı anda birden çok yön basılıysa en son basılan geçerli.
    /// </summary>
    public sealed class KeyboardInput : IInputSource
    {
        private readonly int _scheme;
        private readonly List<int> _order = new();

        public KeyboardInput(int scheme) => _scheme = scheme;

        /// <summary>Yön tuşları: (tuş, dx, dy).</summary>
        public static (Key key, int dx, int dy)[] Dirs(int scheme) => scheme == 0
            ? new[] { (Key.W, 0, -1), (Key.S, 0, 1), (Key.A, -1, 0), (Key.D, 1, 0) }
            : new[] { (Key.UpArrow, 0, -1), (Key.DownArrow, 0, 1), (Key.LeftArrow, -1, 0), (Key.RightArrow, 1, 0) };

        public static Key BombKey(int scheme) => scheme == 0 ? Key.Space : Key.Enter;

        /// <summary>Basılı yön tuşlarından en son basılanı döner (yoksa 0,0). Misafirin tuş gönderimi de kullanır.</summary>
        public static (int dx, int dy) ReadDir(int scheme, List<int> order)
        {
            var kb = Keyboard.current;
            var dirs = Dirs(scheme);
            if (kb == null) { order.Clear(); return (0, 0); }
            for (int i = 0; i < dirs.Length; i++)
            {
                KeyControl k = kb[dirs[i].key];
                if (k.wasPressedThisFrame && !order.Contains(i)) order.Add(i);
                if (!k.isPressed) order.Remove(i);
            }
            if (order.Count == 0) return (0, 0);
            var d = dirs[order[^1]];
            return (d.dx, d.dy);
        }

        public InputFrame Read(Player self, Match match, float dt)
        {
            var (dx, dy) = ReadDir(_scheme, _order);
            var kb = Keyboard.current;
            var bk = kb?[BombKey(_scheme)];
            bool bomb = bk != null && (bk.isPressed || bk.wasPressedThisFrame);
            if (_scheme == 1 && kb != null) bomb |= kb.numpadEnterKey.isPressed;
            return new InputFrame { Dx = dx, Dy = dy, Bomb = bomb };
        }
    }
}
