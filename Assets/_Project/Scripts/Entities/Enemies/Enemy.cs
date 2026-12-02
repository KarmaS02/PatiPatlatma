using System;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Enemies.AI;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Entities.Enemies
{
    /// <summary>
    /// Düşmanların soyut tabanı. Ortak gövde (can, hız, temas hasarı, ölüm) buradadır;
    /// alt sınıf yalnızca stratejisini seçer (<see cref="CreateStrategy"/>) ve isterse hareketten önce
    /// ek bir karar verir (<see cref="BeforeMove"/>, ör. bomba bırakmak).
    /// Davranışın "ne zaman"ı <see cref="EnemyBrain"/>'de (State), "nereye"si stratejidedir (Strategy).
    /// </summary>
    public abstract class Enemy : Character, IAIAgent
    {
        [SerializeField] private EnemyData data;

        public EnemyData Data => data;
        public IMovementStrategy Strategy { get; private set; }
        public EnemyBrain Brain { get; private set; }
        public AIContext Context { get; private set; }

        /// <summary>Durumların ayarladığı hız çarpanı (kovalarken hızlanma).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Herhangi bir düşman bayıldığında (skor, kazanma koşulu — Faz 5).</summary>
        public static event Action<Enemy> AnyDied;

        protected override float MoveSpeed => data.MoveSpeed * SpeedMultiplier;
        protected override int MaxHealth => data != null ? data.MaxHealth : base.MaxHealth;
        protected override float InvulnerabilityDuration => 0.4f;

        /// <summary>Etkinleşmeden önce çağrılmalı (EnemyFactory pasif kopya üzerinde çağırır).</summary>
        public void Configure(EnemyData enemyData) => data = enemyData;

        protected abstract IMovementStrategy CreateStrategy();

        protected override void Awake()
        {
            if (data == null)
            {
                Debug.LogError($"{name}: EnemyData atanmadan etkinleştirildi; düşman devre dışı.", this);
                enabled = false;
                return;
            }

            base.Awake();
            Strategy = CreateStrategy();
            Brain = new EnemyBrain(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (ServiceLocator.TryGet(out AIService ai)) Context = ai.Context;
            else Debug.LogError($"{name}: sahnede AIService yok.", this);
        }

        protected override void Update()
        {
            Brain.Update(Time.deltaTime); // ölü/donmuş olsa da durum makinesi çalışır
            base.Update();
        }

        /// <summary>Character kancası: yalnızca canlı ve donmamışken çalışır → donmuş düşman zararsızdır.</summary>
        protected override void Tick() => HurtPlayersOnContact();

        /// <summary>Devriye/Kovalama durumlarının her kare çağırdığı eylem.</summary>
        public void Act()
        {
            if (!IsAlive || IsFrozen || IsMoving || Context == null) return;

            BeforeMove();
            var direction = Strategy.NextMove(this, Context);
            TryStep(direction);
        }

        /// <summary>Kanca: hareket kararından önce ek eylem (bomba bırakma).</summary>
        protected virtual void BeforeMove() { }

        private void HurtPlayersOnContact()
        {
            if (data.ContactDamage <= 0) return;
            foreach (var player in Grid.Model.GetOccupants<Player>(Position))
                if (player.IsAlive) player.TakeDamage(new DamageInfo(data.ContactDamage, Position, this));
        }

        protected override void OnDeath() => AnyDied?.Invoke(this);

        /// <summary>DeadState süresi dolunca çağırır.</summary>
        public void Despawn() => Destroy(gameObject);
    }
}
