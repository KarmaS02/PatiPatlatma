using System;
using TMPro;
using UnityEngine;

namespace PatiPatlatma.UI
{
    /// <summary>Kazanma / kaybetme paneli. Birincil buton sonuca göre "Sonraki bölüm", "Tekrar oyna" ya da "Tekrar dene" olur.</summary>
    public sealed class ResultScreen : UIScreen
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private UnityEngine.UI.Button primaryButton;
        [SerializeField] private TMP_Text primaryLabel;
        [SerializeField] private UnityEngine.UI.Button menuButton;
        [SerializeField] private Color winColor = new(0.95f, 0.57f, 0.24f);
        [SerializeField] private Color loseColor = new(1f, 0.45f, 0.4f);

        private int _score;
        private int _highScore;

        public bool? LastOutcome { get; private set; }

        public void Configure(TMP_Text title, TMP_Text score, TMP_Text highScore, UnityEngine.UI.Button primary, TMP_Text primaryText, UnityEngine.UI.Button menu)
        {
            titleText = title;
            scoreText = score;
            highScoreText = highScore;
            primaryButton = primary;
            primaryLabel = primaryText;
            menuButton = menu;
        }

        protected override void OnInitialize()
        {
            Bind(menuButton, Commands.QuitToMenu);
            Channels.OnScoreChanged.Subscribe(OnScore);
            Channels.OnHighScoreChanged.Subscribe(OnHighScore);
        }

        protected override void OnTeardown()
        {
            Channels.OnScoreChanged.Unsubscribe(OnScore);
            Channels.OnHighScoreChanged.Unsubscribe(OnHighScore);
        }

        public void ShowOutcome(bool won)
        {
            LastOutcome = won;
            Action primary;
            if (!won)
            {
                titleText.text = "OYUN BİTTİ";
                primaryLabel.text = "TEKRAR DENE";
                primary = Commands.RestartLevel;
            }
            else if (Commands.HasNextLevel)
            {
                titleText.text = "BÖLÜM TAMAM!";
                primaryLabel.text = "SONRAKİ BÖLÜM";
                primary = Commands.NextLevel;
            }
            else
            {
                titleText.text = "TEBRİKLER!";
                primaryLabel.text = "TEKRAR OYNA";
                primary = Commands.StartNewGame;
            }

            titleText.color = won ? winColor : loseColor;
            Bind(primaryButton, primary);
            Refresh();
            SetVisible(true);
        }

        private void OnScore(int value)
        {
            _score = value;
            Refresh();
        }

        private void OnHighScore(int value)
        {
            _highScore = value;
            Refresh();
        }

        private void Refresh()
        {
            scoreText.text = $"SKOR: {_score}";
            highScoreText.text = _score > 0 && _score >= _highScore ? "YENİ REKOR!" : $"EN YÜKSEK: {_highScore}";
        }
    }
}
