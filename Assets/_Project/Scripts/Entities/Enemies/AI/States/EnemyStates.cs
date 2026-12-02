namespace PatiPatlatma.Entities.Enemies.AI.States
{
    /// <summary>Düşman beyninin bir durumu (State). Her durum giriş/çıkış ve kare davranışını kendisi tanımlar.</summary>
    public interface IEnemyState
    {
        string Name { get; }
        void Enter(Enemy enemy);
        void Exit(Enemy enemy);
        void Tick(Enemy enemy, float deltaTime);
    }

    /// <summary>Devriye: normal hızda strateji ne derse onu yapar.</summary>
    public sealed class PatrolState : IEnemyState
    {
        public string Name => "Patrol";
        public void Enter(Enemy enemy) => enemy.SpeedMultiplier = 1f;
        public void Exit(Enemy enemy) { }
        public void Tick(Enemy enemy, float deltaTime) => enemy.Act();
    }

    /// <summary>Kovalama: hedef görüldü; hız EnemyData'daki çarpanla artar (köpek koşar).</summary>
    public sealed class ChaseState : IEnemyState
    {
        public string Name => "Chase";
        public void Enter(Enemy enemy) => enemy.SpeedMultiplier = enemy.Data.ChaseSpeedMultiplier;
        public void Exit(Enemy enemy) => enemy.SpeedMultiplier = 1f;
        public void Tick(Enemy enemy, float deltaTime) => enemy.Act();
    }

    /// <summary>Donmuş: hiçbir şey yapmaz ve temas hasarı vermez; süre Character tarafından tutulur.</summary>
    public sealed class FrozenState : IEnemyState
    {
        public string Name => "Frozen";
        public void Enter(Enemy enemy) { }
        public void Exit(Enemy enemy) { }
        public void Tick(Enemy enemy, float deltaTime) { }
    }

    /// <summary>Ölü: bayılma karesi bir süre görünür, sonra düşman sahneden kalkar.</summary>
    public sealed class DeadState : IEnemyState
    {
        private float _remaining;

        public string Name => "Dead";
        public void Enter(Enemy enemy) => _remaining = enemy.Data.DespawnDelay;
        public void Exit(Enemy enemy) { }

        public void Tick(Enemy enemy, float deltaTime)
        {
            _remaining -= deltaTime;
            if (_remaining <= 0f) enemy.Despawn();
        }
    }
}
