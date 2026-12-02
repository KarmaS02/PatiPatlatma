using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// Fitilli bombaların ortak tabanı: süre dolunca patlar ve tekmelenebilir.
    /// Fare kapanı fitilsiz ve tekmelenemez olduğu için bu sınıftan DEĞİL doğrudan Bomb'dan türer
    /// (IKickable'ı taban sınıfa koyup Mine'da "desteklemiyorum" demek LSP ihlali olurdu).
    /// </summary>
    [RequireComponent(typeof(GridMover))]
    public abstract class FusedBomb : Bomb, IKickable
    {
        [SerializeField, Min(1f)] private float kickSpeed = 9f;

        private GridMover _mover;
        private float _remaining;
        private Direction _kickDirection;

        public float FuseRemaining => _remaining;
        public override float Urgency => Data == null ? 0f : 1f - Mathf.Clamp01(_remaining / Data.FuseTime);
        public bool CanBeKicked => !HasExploded && !_mover.IsMoving;

        protected virtual void Awake()
        {
            _mover = GetComponent<GridMover>();
            _mover.StepCompleted += OnSlideStep;
        }

        protected override void OnArmed()
        {
            _remaining = Data.FuseTime;
            _kickDirection = Direction.None;
        }

        protected override void Update()
        {
            base.Update();
            if (HasExploded) return;

            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) Detonate();
        }

        public void Kick(Direction direction)
        {
            if (!CanBeKicked) return;
            _mover.CellsPerSecond = kickSpeed;
            _kickDirection = _mover.TryMove(direction) ? direction : Direction.None;
        }

        private void OnSlideStep(GridPosition _)
        {
            if (_kickDirection == Direction.None || HasExploded) return;
            if (!_mover.TryMove(_kickDirection)) _kickDirection = Direction.None;
        }
    }
}
