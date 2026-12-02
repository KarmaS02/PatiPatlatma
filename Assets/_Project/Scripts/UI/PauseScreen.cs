using UnityEngine;

namespace PatiPatlatma.UI
{
    /// <summary>Duraklatma paneli. Escape ile de kapanır (oyuncu girdisi → GameManager.TogglePause).</summary>
    public sealed class PauseScreen : UIScreen
    {
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button menuButton;

        public void Configure(UnityEngine.UI.Button resume, UnityEngine.UI.Button restart, UnityEngine.UI.Button menu)
        {
            resumeButton = resume;
            restartButton = restart;
            menuButton = menu;
        }

        protected override void OnInitialize()
        {
            Bind(resumeButton, Commands.TogglePause);
            Bind(restartButton, Commands.RestartLevel);
            Bind(menuButton, Commands.QuitToMenu);
        }
    }
}
