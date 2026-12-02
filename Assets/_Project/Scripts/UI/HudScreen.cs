using PatiPatlatma.Core.Events;
using PatiPatlatma.Data;
using TMPro;
using UnityEngine;

namespace PatiPatlatma.UI
{
    /// <summary>
    /// Oyun içi gösterge: can, skor, süre, seçili bomba, güçler, kalan düşman. Değerleri yalnızca kanallardan alır;
    /// metinler sadece değer değişince yazılır (TMP her karede yeniden düzen hesaplamaz). Sık değişen metinler
    /// prefab'da kendi alt kanvasındadır.
    /// </summary>
    public sealed class HudScreen : UIScreen
    {
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text enemiesText;
        [SerializeField] private UnityEngine.UI.Image bombIcon;
        [SerializeField] private TMP_Text bombNameText;
        [SerializeField] private TMP_Text bombCountText;
        [SerializeField] private TMP_Text rangeText;
        [SerializeField] private GameObject shieldIcon;
        [SerializeField] private GameObject kickIcon;
        [SerializeField] private Color timerColor = Color.white;
        [SerializeField] private Color timerWarningColor = new(1f, 0.45f, 0.4f);
        [SerializeField, Min(0)] private int warningSeconds = 10;

        public void Configure(TMP_Text level, TMP_Text lives, TMP_Text score, TMP_Text timer, TMP_Text enemies,
            UnityEngine.UI.Image bomb, TMP_Text bombName, TMP_Text bombCount, TMP_Text range, GameObject shield, GameObject kick)
        {
            levelText = level;
            livesText = lives;
            scoreText = score;
            timerText = timer;
            enemiesText = enemies;
            bombIcon = bomb;
            bombNameText = bombName;
            bombCountText = bombCount;
            rangeText = range;
            shieldIcon = shield;
            kickIcon = kick;
        }

        protected override void OnInitialize()
        {
            Channels.OnLevelStarted.Subscribe(ShowLevel);
            Channels.OnHealthChanged.Subscribe(ShowLives);
            Channels.OnScoreChanged.Subscribe(ShowScore);
            Channels.OnTimerTick.Subscribe(ShowTimer);
            Channels.OnEnemyKilled.Subscribe(ShowEnemies);
            Channels.OnBombTypeChanged.Subscribe(ShowBomb);
            Channels.OnStatsChanged.Subscribe(ShowStats);
        }

        protected override void OnTeardown()
        {
            Channels.OnLevelStarted.Unsubscribe(ShowLevel);
            Channels.OnHealthChanged.Unsubscribe(ShowLives);
            Channels.OnScoreChanged.Unsubscribe(ShowScore);
            Channels.OnTimerTick.Unsubscribe(ShowTimer);
            Channels.OnEnemyKilled.Unsubscribe(ShowEnemies);
            Channels.OnBombTypeChanged.Unsubscribe(ShowBomb);
            Channels.OnStatsChanged.Unsubscribe(ShowStats);
        }

        private void ShowLevel(string name) => levelText.text = name;
        private void ShowLives(int lives) => livesText.text = $"x{lives}";
        private void ShowScore(int score) => scoreText.text = score.ToString("D6");
        private void ShowEnemies(int count) => enemiesText.text = $"x{count}";

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--";
            int s = Mathf.CeilToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }

        private void ShowTimer(float seconds)
        {
            timerText.text = FormatTime(seconds);
            timerText.color = seconds >= 0f && seconds <= warningSeconds ? timerWarningColor : timerColor;
        }

        private void ShowBomb(BombData bomb)
        {
            bombIcon.enabled = bomb != null && bomb.Icon != null;
            if (bomb == null)
            {
                bombNameText.text = "-";
                return;
            }

            bombIcon.sprite = bomb.Icon;
            bombNameText.text = bomb.DisplayName;
        }

        private void ShowStats(PlayerStatsSnapshot stats)
        {
            bombCountText.text = $"{stats.AvailableBombs}/{stats.MaxBombs}";
            rangeText.text = stats.Range.ToString();
            shieldIcon.SetActive(stats.HasShield);
            kickIcon.SetActive(stats.CanKick);
        }
    }
}
