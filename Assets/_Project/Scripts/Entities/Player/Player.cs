using PatiPatlatma.Data;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Entities.Players
{
    /// <summary>
    /// Oyuncu kedisi. Girdiyi <see cref="PlayerInputHandler"/>'dan, hızı <see cref="PlayerStats"/>'tan alır;
    /// hareketi taban sınıfın TryStep'i ile GridMover'a devreder.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public sealed class Player : Character
    {
        [SerializeField] private PlayerConfig config;

        private PlayerInputHandler _input;
        private readonly DirectionResolver _directions = new();

        public PlayerStats Stats { get; private set; }

        protected override float MoveSpeed => Stats.Speed;

        public void SetConfig(PlayerConfig playerConfig) => config = playerConfig;

        protected override void Awake()
        {
            base.Awake();
            _input = GetComponent<PlayerInputHandler>();
            if (config == null)
            {
                Debug.LogWarning("Player: PlayerConfig atanmadı, varsayılan değerler kullanılıyor.", this);
                config = PlayerConfig.CreateRuntime();
            }

            Stats = new PlayerStats(config);
        }

        protected override void Tick()
        {
            _directions.Update(_input.MoveInput);
            if (IsMoving) return;

            var primary = _directions.Primary;
            if (primary == Direction.None) return;

            // Birincil yön kapalıysa ikincile kay (köşe affı); yüz yine birincil yöne döner.
            if (!TryStep(primary) && !TryStep(_directions.Secondary))
                Facing = primary;
        }

        protected override void OnDeath()
        {
            // Faz 5: can azaltma, yeniden doğma, GameEvent yayını.
            Debug.Log("Kedi yakalandı!");
        }
    }
}
