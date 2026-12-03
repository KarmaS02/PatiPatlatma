using TMPro;
using UnityEngine;

namespace PatiPatlatma.UI
{
    /// <summary>Başlık, "Oyna" / "Çıkış" ve kalıcı en yüksek skor.</summary>
    public sealed class MainMenuScreen : UIScreen
    {
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;
        [SerializeField] private TMP_Text highScoreText;

        public void Configure(UnityEngine.UI.Button play, UnityEngine.UI.Button quit, TMP_Text highScore)
        {
            playButton = play;
            quitButton = quit;
            highScoreText = highScore;
        }

        protected override void OnInitialize()
        {
            Bind(playButton, Commands.StartNewGame);
            Bind(quitButton, Commands.QuitApplication);
            if (GameFlow.GameManager.ReturnToArena != null && quitButton != null)
            {
                var label = quitButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = "PATİ ARENA";
            }
            Channels.OnHighScoreChanged.Subscribe(ShowHighScore);
        }

        protected override void OnTeardown() => Channels.OnHighScoreChanged.Unsubscribe(ShowHighScore);

        private void ShowHighScore(int value) => highScoreText.text = $"EN YÜKSEK SKOR: {value}";
    }
}
