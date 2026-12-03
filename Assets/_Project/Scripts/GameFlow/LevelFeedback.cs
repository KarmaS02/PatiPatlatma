using System.Collections.Generic;
using PatiPatlatma.Audio;
using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Events;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Entities;
using PatiPatlatma.Entities.Enemies;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.FX;
using PatiPatlatma.Interfaces;
using PatiPatlatma.MapObjects;
using PatiPatlatma.PowerUps;
using UnityEngine;

namespace PatiPatlatma.GameFlow
{
    /// <summary>
    /// Bölüm içi geri bildirim çevirmeni (Observer): oyun nesnelerinin olaylarını "şu ses çalınsın" ve "kamera sarsılsın"
    /// kanal olaylarına çevirir. Oyun sınıfları ses ya da kamera bilmez; ses çalar ve kamera da oyun sınıflarını bilmez.
    /// Bölüm sahnesiyle birlikte yok olur, statik olay abonelikleri sızmaz.
    /// </summary>
    public sealed class LevelFeedback : MonoBehaviour
    {
        public const float FireShake = 2f;
        public const float LaserShake = 1f;

        private GameEventChannels _channels;
        private ExplosionService _explosions;
        private BombFactory _bombs;
        private Player _player;

        public void Begin(GameEventChannels channels, Player player)
        {
            _channels = channels;
            _player = player;
            ServiceLocator.TryGet(out _explosions);
            ServiceLocator.TryGet(out _bombs);

            if (_explosions != null) _explosions.Exploded += OnExploded;
            if (_bombs != null) _bombs.BombSpawned += OnBombSpawned;
            DestructibleBlock.AnyBroken += OnBoxBroken;
            PowerUp.AnyCollected += OnPowerUp;
            Enemy.AnyDied += OnEnemyDied;
            if (_player != null)
            {
                _player.Damaged += OnPlayerDamaged;
                _player.Died += OnPlayerDied;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out CameraShake shake)) shake = cam.gameObject.AddComponent<CameraShake>();
                shake.Configure(channels);
            }
        }

        private void OnDestroy()
        {
            if (_explosions != null) _explosions.Exploded -= OnExploded;
            if (_bombs != null) _bombs.BombSpawned -= OnBombSpawned;
            DestructibleBlock.AnyBroken -= OnBoxBroken;
            PowerUp.AnyCollected -= OnPowerUp;
            Enemy.AnyDied -= OnEnemyDied;
            if (_player != null)
            {
                _player.Damaged -= OnPlayerDamaged;
                _player.Died -= OnPlayerDied;
            }
        }

        private void Play(SoundId id) => _channels?.OnSound.Raise(id);

        private void OnExploded(ExplosionRequest request, IReadOnlyList<ExplosionCell> cells)
        {
            switch (request.Effect.Visual)
            {
                case ExplosionVisual.Ice:
                    Play(SoundId.IceBlast);
                    break;
                case ExplosionVisual.Laser:
                    Play(SoundId.LaserZap);
                    _channels.OnCameraShake.Raise(LaserShake);
                    break;
                default:
                    Play(SoundId.Explosion);
                    _channels.OnCameraShake.Raise(FireShake);
                    break;
            }
        }

        private void OnBombSpawned(Bomb bomb) => Play(SoundId.BombPlace);
        private void OnBoxBroken(DestructibleBlock block) => Play(SoundId.BoxBreak);
        private void OnPowerUp(PowerUp powerUp, Player player) => Play(SoundId.PowerUp);
        private void OnEnemyDied(Enemy enemy) => Play(SoundId.EnemyDefeat);

        private void OnPlayerDamaged(Character character, DamageInfo damage)
        {
            if (character.IsAlive) Play(SoundId.PlayerHurt); // ölümcül darbede yalnız ölüm sesi çalsın
        }

        private void OnPlayerDied(Character character) => Play(SoundId.PlayerDeath);
    }
}
