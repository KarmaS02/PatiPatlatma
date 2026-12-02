using System;
using PatiPatlatma.Entities.Enemies.AI.States;

namespace PatiPatlatma.Entities.Enemies.AI
{
    /// <summary>
    /// Düşmanın durum makinesi. Geçiş kuralları tek yerde ve öncelik sırasıyla:
    /// Ölü &gt; Donmuş &gt; Kovalama (strateji hedefi izliyorsa) &gt; Devriye.
    /// Ne yapılacağını (yön) strateji, ne zaman ve hangi hızda yapılacağını durum belirler.
    /// </summary>
    public sealed class EnemyBrain
    {
        private readonly Enemy _enemy;
        private readonly IEnemyState _patrol = new PatrolState();
        private readonly IEnemyState _chase = new ChaseState();
        private readonly IEnemyState _frozen = new FrozenState();
        private readonly IEnemyState _dead = new DeadState();

        public IEnemyState Current { get; private set; }

        public event Action<IEnemyState, IEnemyState> StateChanged;

        public EnemyBrain(Enemy enemy)
        {
            _enemy = enemy;
        }

        public void Update(float deltaTime)
        {
            var next = Decide();
            if (next != Current)
            {
                var previous = Current;
                previous?.Exit(_enemy);
                Current = next;
                next.Enter(_enemy);
                StateChanged?.Invoke(previous, next);
            }

            Current.Tick(_enemy, deltaTime);
        }

        private IEnemyState Decide()
        {
            if (!_enemy.IsAlive) return _dead;
            if (_enemy.IsFrozen) return _frozen;
            if (_enemy.Strategy is ITrackingStrategy tracking && _enemy.Context != null &&
                tracking.IsTracking(_enemy, _enemy.Context)) return _chase;
            return _patrol;
        }
    }
}
