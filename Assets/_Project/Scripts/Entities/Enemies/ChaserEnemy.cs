using PatiPatlatma.Entities.Enemies.AI;
using PatiPatlatma.Entities.Enemies.AI.Strategies;

namespace PatiPatlatma.Entities.Enemies
{
    /// <summary>Köpek: oyuncunun kokusunu alınca BFS ile en kısa yoldan ve daha hızlı kovalar.</summary>
    public sealed class ChaserEnemy : Enemy
    {
        protected override IMovementStrategy CreateStrategy() =>
            new ChaseStrategy(Data.DetectionRange, new RandomWanderStrategy(turnChance: 0.35f));
    }
}
