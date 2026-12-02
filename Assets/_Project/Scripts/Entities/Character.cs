using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Entities
{
    /// <summary>
    /// Hareket edebilen canlıların soyut tabanı (Player, Enemy). Hareketi kendisi yapmaz,
    /// <see cref="GridMover"/> bileşenine devreder (composition over inheritance).
    /// Faz 2'de IDamageable / IFreezable buraya eklenecek.
    /// </summary>
    [RequireComponent(typeof(GridMover))]
    public abstract class Character : GridEntity
    {
        protected GridMover Mover { get; private set; }

        public Direction Facing { get; protected set; } = Direction.Down;
        public bool IsAlive { get; private set; } = true;
        public bool IsMoving => Mover != null && Mover.IsMoving;

        /// <summary>Saniyedeki hücre sayısı. Player bunu PlayerStats'tan, Enemy EnemyData'dan alır.</summary>
        protected abstract float MoveSpeed { get; }

        // Karakterler birbirinin içinden geçebilir (Bomberman kuralı); patlamayı durdurmazlar.
        public override bool BlocksExplosion => false;
        public override bool BlocksMovementFor(IGridOccupant mover) => false;

        protected virtual void Awake() => Mover = GetComponent<GridMover>();

        protected virtual void Update()
        {
            if (!IsAlive) return;
            Mover.CellsPerSecond = MoveSpeed;
            Tick();
        }

        /// <summary>Alt sınıfın her kare kararı (girdi okuma, AI). Template Method kancası.</summary>
        protected abstract void Tick();

        protected bool TryStep(Direction direction)
        {
            if (direction == Direction.None) return false;
            Facing = direction;
            return Mover.TryMove(direction);
        }

        public void Kill()
        {
            if (!IsAlive) return;
            IsAlive = false;
            Mover.Stop();
            OnDeath();
        }

        /// <summary>Ölüm davranışı alt sınıfa özeldir (oyuncu can kaybeder, düşman skor verir).</summary>
        protected abstract void OnDeath();
    }
}
