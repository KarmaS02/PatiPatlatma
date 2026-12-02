using PatiPatlatma.Entities.Enemies.AI;
using PatiPatlatma.Entities.Enemies.AI.Strategies;

namespace PatiPatlatma.Entities.Enemies
{
    /// <summary>Robot süpürge: amaçsızca dolaşır, yalnızca alevden kaçınır.</summary>
    public sealed class WandererEnemy : Enemy
    {
        protected override IMovementStrategy CreateStrategy() => new RandomWanderStrategy(turnChance: 0.2f);
    }
}
