using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>
    /// Oyunun bütün olay kanallarını tek asset'te toplayan kayıt. Yayıncı (GameManager/LevelSession) ve dinleyiciler
    /// (UI görünümleri) aynı kayda bağlanır; kanal eklemek tüketicilere dokunmadan yapılabilir.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Channels", fileName = "GameEventChannels")]
    public sealed class GameEventChannels : ScriptableObject
    {
        [SerializeField] private GameStateGameEvent stateChanged;
        [SerializeField] private IntGameEvent scoreChanged;
        [SerializeField] private IntGameEvent highScoreChanged;
        [SerializeField] private IntGameEvent healthChanged;
        [SerializeField] private BombDataGameEvent bombTypeChanged;
        [SerializeField] private StatsGameEvent statsChanged;
        [SerializeField] private IntGameEvent enemyKilled;
        [SerializeField] private FloatGameEvent timerTick;
        [SerializeField] private StringGameEvent levelStarted;

        public GameStateGameEvent OnStateChanged => stateChanged;
        public IntGameEvent OnScoreChanged => scoreChanged;
        public IntGameEvent OnHighScoreChanged => highScoreChanged;
        /// <summary>Kalan can sayısı.</summary>
        public IntGameEvent OnHealthChanged => healthChanged;
        public BombDataGameEvent OnBombTypeChanged => bombTypeChanged;
        public StatsGameEvent OnStatsChanged => statsChanged;
        /// <summary>Bir düşman bayıldığında yayınlanır; değer kalan düşman sayısıdır (bölüm başında da yayınlanır).</summary>
        public IntGameEvent OnEnemyKilled => enemyKilled;
        /// <summary>Kalan saniye; süresiz bölümlerde -1.</summary>
        public FloatGameEvent OnTimerTick => timerTick;
        public StringGameEvent OnLevelStarted => levelStarted;

        [Header("Geri bildirim (ses, efekt)")]
        [SerializeField] private SoundGameEvent sound;
        [SerializeField] private FloatGameEvent cameraShake;

        /// <summary>Çalınacak ses; dinleyiciler replay:false ile abone olur.</summary>
        public SoundGameEvent OnSound => sound;
        /// <summary>Kamera sarsıntısı; değer şiddettir (piksel).</summary>
        public FloatGameEvent OnCameraShake => cameraShake;

        /// <summary>Yeni oyunda önceki oturumun son değerleri tekrar oynatılmasın (yüksek skor hariç).</summary>
        public void ClearSessionValues()
        {
            scoreChanged.ClearValue();
            healthChanged.ClearValue();
            bombTypeChanged.ClearValue();
            statsChanged.ClearValue();
            enemyKilled.ClearValue();
            timerTick.ClearValue();
            levelStarted.ClearValue();
        }

        /// <summary>Testler ve kod içi kurulum için: bütün kanalları bellekte oluşturur.</summary>
        public static GameEventChannels CreateRuntime()
        {
            var c = CreateInstance<GameEventChannels>();
            c.Configure(CreateInstance<GameStateGameEvent>(), CreateInstance<IntGameEvent>(), CreateInstance<IntGameEvent>(),
                CreateInstance<IntGameEvent>(), CreateInstance<BombDataGameEvent>(), CreateInstance<StatsGameEvent>(),
                CreateInstance<IntGameEvent>(), CreateInstance<FloatGameEvent>(), CreateInstance<StringGameEvent>());
            c.ConfigureFeedback(CreateInstance<SoundGameEvent>(), CreateInstance<FloatGameEvent>());
            return c;
        }

        public void ConfigureFeedback(SoundGameEvent soundEvent, FloatGameEvent shakeEvent)
        {
            sound = soundEvent;
            cameraShake = shakeEvent;
        }

        /// <summary>Yalnızca üretim aracı ve <see cref="CreateRuntime"/> kullanır; oyun sırasında çağrılmaz.</summary>
        public void Configure(GameStateGameEvent state, IntGameEvent score, IntGameEvent highScore, IntGameEvent health,
            BombDataGameEvent bombType, StatsGameEvent stats, IntGameEvent killed, FloatGameEvent timer, StringGameEvent level)
        {
            stateChanged = state;
            scoreChanged = score;
            highScoreChanged = highScore;
            healthChanged = health;
            bombTypeChanged = bombType;
            statsChanged = stats;
            enemyKilled = killed;
            timerTick = timer;
            levelStarted = level;
        }
    }
}
