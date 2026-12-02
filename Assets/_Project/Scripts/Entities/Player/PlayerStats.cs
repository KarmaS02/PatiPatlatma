using System;
using PatiPatlatma.Data;
using UnityEngine;

namespace PatiPatlatma.Entities.Players
{
    /// <summary>
    /// Oyuncunun değişebilir runtime istatistikleri. Setter'lar private; değişiklik yalnızca
    /// anlamlı metotlarla yapılır ve <see cref="Changed"/> olayı yayılır (HUD bunu dinler).
    /// </summary>
    public sealed class PlayerStats
    {
        private readonly float _maxSpeed;

        public float Speed { get; private set; }
        public int MaxBombs { get; private set; }
        public int Range { get; private set; }
        public bool HasShield { get; private set; }
        public bool CanKick { get; private set; }

        public event Action<PlayerStats> Changed;

        public PlayerStats(PlayerConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            _maxSpeed = config.MaxMoveSpeed;
            Speed = config.MoveSpeed;
            MaxBombs = config.StartingBombs;
            Range = config.StartingRange;
        }

        public void AddSpeed(float amount) => Set(() => Speed = Mathf.Min(_maxSpeed, Speed + amount));
        public void AddBombs(int amount) => Set(() => MaxBombs = Mathf.Max(1, MaxBombs + amount));
        public void AddRange(int amount) => Set(() => Range = Mathf.Max(1, Range + amount));
        public void SetShield(bool value) => Set(() => HasShield = value);
        public void EnableKick() => Set(() => CanKick = true);

        private void Set(Action change)
        {
            change();
            Changed?.Invoke(this);
        }
    }
}
