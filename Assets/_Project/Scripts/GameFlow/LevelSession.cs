using System.Collections;
using PatiPatlatma.Core.Events;
using PatiPatlatma.Core.Session;
using PatiPatlatma.Data;
using PatiPatlatma.Entities;
using PatiPatlatma.Entities.Enemies;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Level;
using PatiPatlatma.MapObjects;
using PatiPatlatma.PowerUps;
using UnityEngine;

namespace PatiPatlatma.GameFlow
{
    /// <summary>
    /// Tek bir bölümün kuralları: süre, ölüm/yeniden doğma, kazanma koşulu ve skor kaynakları. Oyun nesnelerinin
    /// olaylarını dinler, sonuçları olay kanallarına yayınlar ve bölüm bitince <see cref="GameManager"/>'a bildirir.
    /// Bölüm sahnesiyle birlikte yok olur; böylece statik olay abonelikleri sahne dışına taşmaz.
    /// </summary>
    public sealed class LevelSession : MonoBehaviour
    {
        private GameManager _game;
        private GameEventChannels _channels;
        private LevelBuilder _builder;
        private Player _player;
        private PlayerInputHandler _input;
        private EnemyFactory _enemies;
        private bool _hasEnemies;

        public LevelTimer Timer { get; private set; }
        public bool IsEnded { get; private set; }

        public void Begin(GameManager game, LevelBuilder builder, LevelData level)
        {
            _game = game;
            _channels = game.Channels;
            _builder = builder;
            _player = builder.Player;
            _input = _player.GetComponent<PlayerInputHandler>();
            _enemies = Core.Services.ServiceLocator.Get<EnemyFactory>();
            _hasEnemies = builder.Enemies.Count > 0; // düşmansız (test) bölüm kendiliğinden kazanılmaz

            Timer = new LevelTimer(level.TimeLimit);
            Timer.SecondChanged += s => _channels.OnTimerTick.Raise(s);
            Timer.Expired += OnTimeUp;

            _player.Died += OnPlayerDied;
            _player.Stats.Changed += _ => PublishStats();
            _player.Bombs.CountChanged += (_, _) => PublishStats();
            _player.Bombs.CurrentChanged += _channels.OnBombTypeChanged.Raise;
            if (_input != null) _input.PausePressed += _game.TogglePause;

            _enemies.EnemyDied += OnEnemyDied;
            _enemies.AllEnemiesDefeated += OnAllEnemiesDefeated;
            Enemy.AnyDied += ScoreEnemy;
            DestructibleBlock.AnyBroken += ScoreBox;
            PowerUp.AnyCollected += ScorePowerUp;

            _game.GameplayInputLockChanged += ApplyInputLock;
            ApplyInputLock(_game.GameplayInputLocked);

            // Başlangıç değerleri: HUD sahne yüklenir yüklenmez doğru görünsün.
            _channels.OnTimerTick.Raise(Timer.DisplaySeconds);
            _channels.OnEnemyKilled.Raise(_enemies.Alive.Count);
            _channels.OnBombTypeChanged.Raise(_player.Bombs.Current);
            PublishStats();

            Timer.Start();
        }

        private void Update()
        {
            if (Timer != null && !IsEnded) Timer.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            Enemy.AnyDied -= ScoreEnemy;
            DestructibleBlock.AnyBroken -= ScoreBox;
            PowerUp.AnyCollected -= ScorePowerUp;
            if (_game != null) _game.GameplayInputLockChanged -= ApplyInputLock;
            if (_input != null && _game != null) _input.PausePressed -= _game.TogglePause;
            if (_enemies != null)
            {
                _enemies.EnemyDied -= OnEnemyDied;
                _enemies.AllEnemiesDefeated -= OnAllEnemiesDefeated;
            }
        }

        private void ApplyInputLock(bool locked)
        {
            if (_player != null) _player.InputLocked = locked;
        }

        private void PublishStats()
        {
            var s = _player.Stats;
            _channels.OnStatsChanged.Raise(new PlayerStatsSnapshot(s.MaxBombs, _player.Bombs.ActiveCount, s.Range, s.Speed, s.HasShield, s.CanKick));
        }

        // ---------- Skor kaynakları ----------

        private void ScoreEnemy(Enemy enemy) => _game.Score.Add(enemy.Data != null ? enemy.Data.ScoreValue : 0);
        private void ScoreBox(DestructibleBlock _) => _game.Score.Add(ScoreRules.BoxBroken);
        private void ScorePowerUp(PowerUp _, Player __) => _game.Score.Add(ScoreRules.PowerUpCollected);

        // ---------- Kurallar ----------

        private void OnEnemyDied(Enemy _) => _channels.OnEnemyKilled.Raise(_enemies.Alive.Count);

        private void OnAllEnemiesDefeated()
        {
            if (!_hasEnemies || IsEnded) return;
            End();
            StartCoroutine(After(_game.ResultDelay, () => _game.CompleteLevel(Timer.Remaining)));
        }

        private void OnPlayerDied(Character _)
        {
            if (IsEnded) return;
            if (_game.Lives.LoseLife())
            {
                StartCoroutine(After(_game.RespawnDelay, Respawn));
                return;
            }

            End();
            StartCoroutine(After(_game.ResultDelay, _game.FailLevel));
        }

        private void OnTimeUp()
        {
            if (IsEnded) return;
            End();
            if (_player.IsAlive) _player.Kill(); // süre doldu: kedi yakalanır
            StartCoroutine(After(_game.ResultDelay, _game.FailLevel));
        }

        private void Respawn()
        {
            if (IsEnded || _player == null) return;
            _player.Respawn(_builder.Layout.PlayerSpawn);
        }

        private void End()
        {
            IsEnded = true;
            Timer.Stop();
        }

        private static IEnumerator After(float seconds, System.Action action)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
            action();
        }
    }
}
