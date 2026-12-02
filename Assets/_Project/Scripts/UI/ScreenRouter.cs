using PatiPatlatma.Core;
using PatiPatlatma.Core.Events;
using PatiPatlatma.Core.States;
using UnityEngine;

namespace PatiPatlatma.UI
{
    /// <summary>
    /// Oyun durumu kanalını dinleyip hangi ekranların görüneceğine karar verir. Ekranlar birbirini tanımaz;
    /// yeni bir ekran eklemek yalnızca bu eşlemeyi değiştirir.
    /// </summary>
    public sealed class ScreenRouter : MonoBehaviour
    {
        [SerializeField] private GameEventChannels channels;
        [SerializeField] private MainMenuScreen mainMenu;
        [SerializeField] private HudScreen hud;
        [SerializeField] private PauseScreen pause;
        [SerializeField] private ResultScreen result;

        public void Configure(GameEventChannels eventChannels, MainMenuScreen menu, HudScreen hudScreen, PauseScreen pauseScreen, ResultScreen resultScreen)
        {
            channels = eventChannels;
            mainMenu = menu;
            hud = hudScreen;
            pause = pauseScreen;
            result = resultScreen;
        }

        private void Awake()
        {
            var commands = GetComponentInParent<IGameCommands>();
            foreach (var screen in new UIScreen[] { mainMenu, hud, pause, result })
            {
                screen.Initialize(channels, commands);
                screen.SetVisible(false);
            }
        }

        private void OnEnable() => channels.OnStateChanged.Subscribe(Route);
        private void OnDisable() => channels.OnStateChanged.Unsubscribe(Route);

        private void OnDestroy()
        {
            foreach (var screen in new UIScreen[] { mainMenu, hud, pause, result })
                if (!ReferenceEquals(screen, null)) screen.Teardown(); // Unity'nin == null'u yok edilmişi atlar; aboneliği yine bırak
        }

        private void Route(GameStateId state)
        {
            bool inLevel = state is GameStateId.Playing or GameStateId.Paused or GameStateId.Win or GameStateId.Lose;
            mainMenu.SetVisible(state == GameStateId.MainMenu);
            hud.SetVisible(inLevel);
            pause.SetVisible(state == GameStateId.Paused);

            if (state is GameStateId.Win or GameStateId.Lose) result.ShowOutcome(state == GameStateId.Win);
            else result.SetVisible(false);
        }
    }
}
