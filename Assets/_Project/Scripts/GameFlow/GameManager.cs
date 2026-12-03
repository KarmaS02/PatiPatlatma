using System;
using PatiPatlatma.Core;
using PatiPatlatma.Core.Events;
using PatiPatlatma.Core.Session;
using PatiPatlatma.Core.States;
using PatiPatlatma.Data;
using PatiPatlatma.Level;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PatiPatlatma.GameFlow
{
    /// <summary>
    /// Sahneler arası yaşayan oyun yöneticisi (Facade + Mediator). Durum makinesini, skoru ve canları sahiplenir;
    /// sahne geçişlerini ve zaman ölçeğini yönetir. Bölüm içi bağlantıları her bölümde yeniden kurulan
    /// <see cref="LevelSession"/>'a bırakır. UI ona yalnızca <see cref="IGameCommands"/> üzerinden komut verir,
    /// durumunu ise olay kanallarından okur.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class GameManager : MonoBehaviour, IGameHost, IGameCommands
    {
        /// <summary>Resources altındaki prefab adı (UI kanvası ile birlikte).</summary>
        public const string ResourcePath = "GameManager";

        [SerializeField] private GameEventChannels channels;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private PlayerConfig playerConfig;
        [SerializeField, Min(0f)] private float respawnDelay = 2f;
        [SerializeField, Min(0f)] private float resultDelay = 1.2f;

        private bool _levelRequested;

        public static GameManager Instance { get; private set; }

        public GameStateMachine States { get; private set; }
        public ScoreService Score { get; private set; }
        public LifeCounter Lives { get; private set; }
        public GameEventChannels Channels => channels;
        public LevelCatalog Catalog => catalog;
        public LevelData CurrentLevel { get; private set; }
        public LevelSession Session { get; private set; }
        public float RespawnDelay => respawnDelay;
        public float ResultDelay => resultDelay;

        public bool GameplayInputLocked { get; private set; } = true;
        public event Action<bool> GameplayInputLockChanged;

        public bool HasNextLevel => catalog != null && catalog.NextAfter(CurrentLevel) != null;

        /// <summary>Yönetici yoksa Resources'taki prefab'dan (yoksa boş bir nesneden) oluşturur.</summary>
        public static GameManager Ensure()
        {
            if (Instance != null) return Instance;
            var prefab = Resources.Load<GameManager>(ResourcePath);
            var manager = prefab != null ? Instantiate(prefab) : new GameObject(ResourcePath).AddComponent<GameManager>();
            manager.name = ResourcePath;
            return manager;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (channels == null) channels = GameEventChannels.CreateRuntime();
            if (playerConfig == null) playerConfig = PlayerConfig.CreateRuntime();

            Score = new ScoreService(new PlayerPrefsHighScoreStore());
            Lives = new LifeCounter(playerConfig.StartingLives);
            Score.ScoreChanged += channels.OnScoreChanged.Raise;
            Score.HighScoreChanged += channels.OnHighScoreChanged.Raise;
            Lives.Changed += channels.OnHealthChanged.Raise;

            channels.ClearSessionValues();
            channels.OnHighScoreChanged.Raise(Score.HighScore);

            States = GameStateMachine.CreateDefault(this);
            States.Changed += (_, next) => channels.OnStateChanged.Raise(next);
            channels.OnStateChanged.Raise(States.CurrentId);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Time.timeScale = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            ReturnToArena = null;
        }

        // ---------- IGameHost ----------

        public void SetTimeScale(float scale) => Time.timeScale = scale;

        public void SetGameplayInputLocked(bool locked)
        {
            if (GameplayInputLocked == locked) return;
            GameplayInputLocked = locked;
            GameplayInputLockChanged?.Invoke(locked);
        }

        // ---------- IGameCommands ----------

        public void StartNewGame()
        {
            if (catalog == null || catalog.First == null)
            {
                Debug.LogError("GameManager: LevelCatalog boş.", this);
                return;
            }

            BeginNewRun();
            LoadLevel(catalog.First);
        }

        public void TogglePause()
        {
            if (States.CurrentId == GameStateId.Playing) States.TryTransition(GameStateId.Paused);
            else if (States.CurrentId == GameStateId.Paused) States.TryTransition(GameStateId.Playing);
        }

        public void RestartLevel()
        {
            if (CurrentLevel == null) return;
            if (Lives.IsGameOver) Lives.Reset(playerConfig.StartingLives); // oyun bittiyse bölümü tam canla dene
            Score.RollbackToCheckpoint();
            LoadLevel(CurrentLevel);
        }

        public void NextLevel()
        {
            var next = catalog != null ? catalog.NextAfter(CurrentLevel) : null;
            if (next == null) QuitToMenu();
            else LoadLevel(next);
        }

        public void QuitToMenu()
        {
            Score.CommitHighScore();
            Session = null;
            CurrentLevel = null;
            _levelRequested = false;
            States.TryTransition(GameStateId.MainMenu);
            SceneManager.LoadScene(catalog != null ? catalog.MenuScene : "MainMenu");
        }

        /// <summary>Hikâye moduna Pati Arena menüsünden girildiyse "Çıkış" oraya döner (null ise uygulama kapanır).</summary>
        public static Action ReturnToArena;

        public void QuitApplication()
        {
            Score.CommitHighScore();
            if (ReturnToArena != null)
            {
                ReturnToArena();
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Bölüm yaşam döngüsü ----------

        /// <summary>
        /// LevelLoader bölümü kurunca çağırır. Menüden gelinmediyse (sahne doğrudan açıldı: editör veya test)
        /// bu yeni bir oyun sayılır.
        /// </summary>
        public void OnLevelLoaded(LevelLoader loader)
        {
            if (!_levelRequested) BeginNewRun();
            _levelRequested = false;

            CurrentLevel = loader.Level;
            Score.MarkCheckpoint();
            channels.OnLevelStarted.Raise(CurrentLevel.DisplayName);

            Session = loader.gameObject.AddComponent<LevelSession>();
            Session.Begin(this, loader.Builder, CurrentLevel);
            loader.gameObject.AddComponent<LevelFeedback>().Begin(channels, loader.Builder.Player);
            States.TryTransition(GameStateId.Playing);
        }

        /// <summary>LevelSession: son düşman da bayıldı.</summary>
        public void CompleteLevel(float remainingSeconds)
        {
            if (States.CurrentId != GameStateId.Playing) return;
            Score.Add(ScoreRules.LevelCleared + ScoreService.TimeBonus(remainingSeconds));
            Score.CommitHighScore();
            States.TryTransition(GameStateId.Win);
        }

        /// <summary>LevelSession: can bitti ya da süre doldu.</summary>
        public void FailLevel()
        {
            if (States.CurrentId != GameStateId.Playing && States.CurrentId != GameStateId.Paused) return;
            Score.CommitHighScore();
            if (States.CurrentId == GameStateId.Paused) States.TryTransition(GameStateId.Playing);
            States.TryTransition(GameStateId.Lose);
        }

        private void BeginNewRun()
        {
            channels.ClearSessionValues();
            Score.ResetForNewGame();
            Lives.Reset(playerConfig.StartingLives);
        }

        private void LoadLevel(LevelData level)
        {
            _levelRequested = true;
            LevelLoader.Pending = level;
            SceneManager.LoadScene(catalog != null ? catalog.GameplayScene : "Gameplay");
        }
    }
}
