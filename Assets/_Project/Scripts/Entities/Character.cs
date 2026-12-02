using System;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Entities
{
    /// <summary>
    /// Hareket edebilen canlıların soyut tabanı (Player, Enemy). Hareketi kendisi yapmaz,
    /// <see cref="GridMover"/> bileşenine devreder (composition over inheritance).
    /// Hasar ve donma ortak kuraldır; ölüm ve hasar emme alt sınıfa özeldir.
    /// </summary>
    [RequireComponent(typeof(GridMover))]
    public abstract class Character : GridEntity, IDamageable, IFreezable
    {
        [SerializeField, Min(1)] private int maxHealth = 1;

        private float _invulnerableUntil;
        private float _frozenUntil;

        protected GridMover Mover { get; private set; }

        public Direction Facing { get; protected set; } = Direction.Down;
        public int Health { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public bool IsMoving => Mover != null && Mover.IsMoving;
        public bool IsFrozen => IsAlive && Time.time < _frozenUntil;
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        public event Action<Character, DamageInfo> Damaged;
        public event Action<Character> Died;
        public event Action<Character, float> FrozenFor;

        /// <summary>Başlangıç canı; düşmanlar EnemyData'dan okur.</summary>
        protected virtual int MaxHealth => maxHealth;

        /// <summary>Saniyedeki hücre sayısı. Player bunu PlayerStats'tan, Enemy EnemyData'dan alır.</summary>
        protected abstract float MoveSpeed { get; }

        /// <summary>Hasar aldıktan sonraki koruma süresi (aynı patlamanın her karede vurmasını engeller).</summary>
        protected virtual float InvulnerabilityDuration => 1f;

        // Karakterler birbirinin içinden geçebilir (Bomberman kuralı); patlamayı durdurmazlar.
        public override bool BlocksExplosion => false;
        public override bool BlocksMovementFor(IGridOccupant mover) => false;

        protected virtual void Awake()
        {
            Mover = GetComponent<GridMover>();
            Health = MaxHealth;
        }

        protected virtual void Update()
        {
            if (!IsAlive || IsFrozen) return;
            Mover.CellsPerSecond = MoveSpeed;
            Tick();
        }

        /// <summary>Alt sınıfın her kare kararı (girdi okuma, AI). Template Method kancası.</summary>
        protected abstract void Tick();

        /// <summary>Bu hücreye girmekte olan (henüz varmamış) karakter için true.</summary>
        public bool IsEntering(GridPosition cell) => Mover != null && Mover.IsMovingTo(cell);

        protected override void OnBeforeTeleport()
        {
            if (Mover != null) Mover.Stop();
        }

        protected bool TryStep(Direction direction)
        {
            if (direction == Direction.None) return false;
            Facing = direction;
            return Mover.TryMove(direction);
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive || IsInvulnerable || damage.Amount <= 0) return;

            if (TryAbsorbDamage(damage))
            {
                MakeInvulnerable(InvulnerabilityDuration);
                return;
            }

            Health -= damage.Amount;
            Damaged?.Invoke(this, damage);

            if (Health <= 0) Kill();
            else MakeInvulnerable(InvulnerabilityDuration);
        }

        /// <summary>Kanca: hasarı tamamen emerse true (ör. oyuncunun çıngıraklı tasması/kalkanı).</summary>
        protected virtual bool TryAbsorbDamage(DamageInfo damage) => false;

        public void Freeze(float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            _frozenUntil = Mathf.Max(_frozenUntil, Time.time + duration);
            Mover.Stop();
            FrozenFor?.Invoke(this, duration);
        }

        public void MakeInvulnerable(float duration) =>
            _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + duration);

        public void Kill()
        {
            if (!IsAlive) return;
            IsAlive = false;
            Health = 0;
            Mover.Stop();
            OnDeath();
            Died?.Invoke(this);
        }

        /// <summary>Ölüm davranışı alt sınıfa özeldir (oyuncu can kaybeder, düşman skor verir).</summary>
        protected abstract void OnDeath();

        /// <summary>Yeniden doğma (Faz 5 can sistemi) için durumu sıfırlar.</summary>
        protected void Revive()
        {
            IsAlive = true;
            Health = MaxHealth;
            _frozenUntil = 0f;
        }
    }
}
