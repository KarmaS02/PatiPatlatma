using System.Collections.Generic;

namespace PatiPatlatma.Core.States
{
    public enum GameStateId
    {
        Boot,
        MainMenu,
        Playing,
        Paused,
        Win,
        Lose,
    }

    /// <summary>
    /// Durumların dünyaya dokunduğu dar arayüz. Durumlar Unity'yi tanımaz; zaman ölçeği ve girdi kilidi
    /// host üzerinden uygulanır (testte sahte host kaydeder).
    /// </summary>
    public interface IGameHost
    {
        void SetTimeScale(float scale);
        void SetGameplayInputLocked(bool locked);
    }

    public interface IGameState
    {
        GameStateId Id { get; }
        bool CanTransitionTo(GameStateId next);
        void Enter(IGameHost host);
        void Exit(IGameHost host);
    }

    /// <summary>Ortak taban: izin verilen geçişler kurucuda bildirilir, Enter/Exit isteğe bağlı kancadır.</summary>
    public abstract class GameState : IGameState
    {
        private readonly HashSet<GameStateId> _allowed;

        protected GameState(params GameStateId[] allowedNext) => _allowed = new HashSet<GameStateId>(allowedNext);

        public abstract GameStateId Id { get; }
        public bool CanTransitionTo(GameStateId next) => _allowed.Contains(next);
        public virtual void Enter(IGameHost host) { }
        public virtual void Exit(IGameHost host) { }
    }

    /// <summary>Uygulama açılışı. Menüye ya da (bölüm sahnesi doğrudan açıldıysa) oyuna geçer.</summary>
    public sealed class BootState : GameState
    {
        public BootState() : base(GameStateId.MainMenu, GameStateId.Playing) { }
        public override GameStateId Id => GameStateId.Boot;
    }

    public sealed class MainMenuState : GameState
    {
        public MainMenuState() : base(GameStateId.Playing) { }
        public override GameStateId Id => GameStateId.MainMenu;

        public override void Enter(IGameHost host)
        {
            host.SetTimeScale(1f);
            host.SetGameplayInputLocked(true);
        }
    }

    /// <summary>Oynanış. Kendine geçiş bölümü yeniden başlatmak / sonraki bölüme geçmek demektir.</summary>
    public sealed class PlayingState : GameState
    {
        public PlayingState() : base(GameStateId.Paused, GameStateId.Win, GameStateId.Lose, GameStateId.MainMenu, GameStateId.Playing) { }
        public override GameStateId Id => GameStateId.Playing;

        public override void Enter(IGameHost host)
        {
            host.SetTimeScale(1f);
            host.SetGameplayInputLocked(false);
        }
    }

    /// <summary>Duraklatma: dünya donar (timeScale 0), UI ölçeksiz zamanla çalışmaya devam eder.</summary>
    public sealed class PausedState : GameState
    {
        public PausedState() : base(GameStateId.Playing, GameStateId.MainMenu) { }
        public override GameStateId Id => GameStateId.Paused;

        public override void Enter(IGameHost host)
        {
            host.SetTimeScale(0f);
            host.SetGameplayInputLocked(true);
        }

        public override void Exit(IGameHost host) => host.SetTimeScale(1f);
    }

    /// <summary>Kazanma/kaybetme ekranı ortak davranışı: dünya arkada sakin akar, oyuncu girdisi kilitlenir.</summary>
    public abstract class ResultState : GameState
    {
        protected ResultState() : base(GameStateId.Playing, GameStateId.MainMenu) { }

        public override void Enter(IGameHost host)
        {
            host.SetTimeScale(1f);
            host.SetGameplayInputLocked(true);
        }
    }

    public sealed class WinState : ResultState
    {
        public override GameStateId Id => GameStateId.Win;
    }

    public sealed class LoseState : ResultState
    {
        public override GameStateId Id => GameStateId.Lose;
    }
}
