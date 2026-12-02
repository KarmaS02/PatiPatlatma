using System.Linq;
using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Entities.Players
{
    /// <summary>
    /// Oyuncu kedisi. Girdiyi <see cref="PlayerInputHandler"/>'dan, hızı <see cref="PlayerStats"/>'tan alır;
    /// hareketi taban sınıfın TryStep'i ile GridMover'a, bomba yaratmayı BombFactory'ye devreder.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public sealed class Player : Character
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private BombData[] bombTypes = System.Array.Empty<BombData>();

        private PlayerInputHandler _input;
        private BombFactory _bombFactory;
        private readonly DirectionResolver _directions = new();

        public PlayerStats Stats { get; private set; }
        public BombInventory Bombs { get; private set; }

        /// <summary>Duraklatma, menü ve sonuç ekranlarında oyun girdisi yok sayılır (LevelSession oyun durumuna göre ayarlar).</summary>
        public bool InputLocked { get; set; }

        public event System.Action<Player> Respawned;

        protected override float MoveSpeed => Stats.Speed;
        protected override float InvulnerabilityDuration => config.InvulnerabilityDuration;

        public void SetConfig(PlayerConfig playerConfig) => config = playerConfig;
        public void SetBombTypes(BombData[] types) => bombTypes = types;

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
            Bombs = new BombInventory(bombTypes, () => Stats.MaxBombs);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _input.PlaceBombPressed += PlaceBomb;
            _input.CycleBombPressed += CycleBomb;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _input.PlaceBombPressed -= PlaceBomb;
            _input.CycleBombPressed -= CycleBomb;
        }

        protected override void Tick()
        {
            _directions.Update(InputLocked ? Vector2.zero : _input.MoveInput);
            if (IsMoving) return;

            var primary = _directions.Primary;
            if (primary == Direction.None) return;

            if (TryStep(primary)) return;
            if (TryKick(primary)) { Facing = primary; return; }

            // Birincil yön kapalıysa ikincile kay (köşe affı); yüz yine birincil yöne döner.
            if (!TryStep(_directions.Secondary)) Facing = primary;
        }

        public void PlaceBomb()
        {
            if (!IsAlive || IsFrozen || InputLocked || !Bombs.CanPlace) return;

            var data = Bombs.Current;
            int range = Mathf.Max(1, Stats.Range + data.RangeModifier);
            if (!Factory.TrySpawn(data, Position, this, range, out var bomb)) return;

            Bombs.NotifyPlaced();
            bomb.Finished += _ => Bombs.NotifyFinished();
        }

        public void CycleBomb()
        {
            if (!IsAlive || InputLocked) return;
            Bombs.Cycle();
        }

        private bool TryKick(Direction direction)
        {
            if (!Stats.CanKick) return false;
            var kickable = Grid.Model.GetOccupants<IKickable>(Position.Step(direction)).FirstOrDefault();
            if (kickable is not { CanBeKicked: true }) return false;
            kickable.Kick(direction);
            return true;
        }

        protected override bool TryAbsorbDamage(DamageInfo damage)
        {
            if (!Stats.HasShield) return false;
            Stats.SetShield(false); // çıngıraklı tasma bir darbeyi emer
            return true;
        }

        /// <summary>Can sistemi LevelSession'dadır; oyuncu yalnızca ölümünü bildirir (Died olayı).</summary>
        protected override void OnDeath() { }

        /// <summary>Can kaldıysa LevelSession çağırır: başlangıç hücresinde, kısa dokunulmazlıkla yeniden doğar. Güçler korunur.</summary>
        public void Respawn(GridPosition cell)
        {
            Teleport(cell);
            Revive();
            Facing = Direction.Down;
            MakeInvulnerable(config.InvulnerabilityDuration);
            Respawned?.Invoke(this);
        }

        private BombFactory Factory => _bombFactory != null ? _bombFactory : (_bombFactory = ServiceLocator.Get<BombFactory>());
    }
}
