using System;
using PatiPatlatma.Data;
using PatiPatlatma.Entities;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.PowerUps
{
    /// <summary>
    /// Yerdeki power-up. Oyuncu hücresine girince toplanır (IStepTrigger → ICollectible);
    /// sonraki bir patlamada yanar. Kutudan çıktığı patlamada yanmaması için kısa bir koruma süresi vardır.
    /// Havuzdan gelir: <see cref="Released"/> bir kez yayılır ve abonelikler temizlenir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PowerUp : GridEntity, ICollectible, IStepTrigger, IExplodable
    {
        [SerializeField, Min(0f)] private float spawnProtection = 0.7f;

        private SpriteRenderer _renderer;
        private float _spawnTime;
        private bool _active;

        public PowerUpData Data { get; private set; }

        /// <summary>Herhangi bir power-up toplandığında (skor, ses, HUD).</summary>
        public static event Action<PowerUp, Player> AnyCollected;

        public event Action<PowerUp> Released;

        public override bool BlocksExplosion => false;
        public override bool BlocksMovementFor(IGridOccupant mover) => false;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        public void Setup(PowerUpData data)
        {
            Data = data ? data : throw new ArgumentNullException(nameof(data));
            _renderer.sprite = data.Icon;
            _spawnTime = Time.time;
            _active = true;
        }

        public void OnEntered(IGridOccupant visitor)
        {
            if (visitor is Player player) Collect(player);
        }

        public void Collect(Player collector)
        {
            if (!_active || collector == null || !collector.IsAlive) return;

            Data.ApplyTo(collector.Stats);
            AnyCollected?.Invoke(this, collector);
            Release();
        }

        public void OnExplosionHit(ExplosionContext context)
        {
            if (!_active || Time.time - _spawnTime < spawnProtection) return;
            Release();
        }

        private void Release()
        {
            _active = false;
            var handlers = Released;
            Released = null;
            handlers?.Invoke(this);
        }
    }
}
