using System;
using System.Collections.Generic;

namespace PatiPatlatma.Core.States
{
    /// <summary>
    /// Oyunun üst düzey durum makinesi (State deseni). Geçiş kuralları durumların kendisindedir; makine yalnızca
    /// sırayı (Exit → Enter → Changed) garanti eder. İzin verilmeyen geçiş reddedilir ve false döner.
    /// </summary>
    public sealed class GameStateMachine
    {
        private readonly Dictionary<GameStateId, IGameState> _states = new();
        private readonly IGameHost _host;

        public IGameState Current { get; private set; }
        public GameStateId CurrentId => Current.Id;

        /// <summary>(önceki, yeni)</summary>
        public event Action<GameStateId, GameStateId> Changed;

        public GameStateMachine(IGameHost host, IEnumerable<IGameState> states, GameStateId initial)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            foreach (var s in states) _states.Add(s.Id, s);
            if (!_states.TryGetValue(initial, out var first))
                throw new ArgumentException($"{initial} durumu tanımlı değil.", nameof(initial));

            Current = first;
            Current.Enter(_host);
        }

        /// <summary>Oyundaki altı durumla kurulu makine.</summary>
        public static GameStateMachine CreateDefault(IGameHost host, GameStateId initial = GameStateId.Boot) =>
            new(host, new IGameState[]
            {
                new BootState(), new MainMenuState(), new PlayingState(),
                new PausedState(), new WinState(), new LoseState(),
            }, initial);

        public bool CanTransitionTo(GameStateId next) => _states.ContainsKey(next) && Current.CanTransitionTo(next);

        public bool TryTransition(GameStateId next)
        {
            if (!CanTransitionTo(next)) return false;

            var previous = Current;
            previous.Exit(_host);
            Current = _states[next];
            Current.Enter(_host);
            Changed?.Invoke(previous.Id, next);
            return true;
        }
    }
}
