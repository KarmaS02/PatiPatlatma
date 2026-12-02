using PatiPatlatma.Grid;

namespace PatiPatlatma.Entities.Enemies.AI.Strategies
{
    /// <summary>
    /// Köpek mantığı: oyuncu algılama menzilindeyse (Manhattan) ve ona giden bir yol varsa BFS ile en kısa yoldan kovalar;
    /// değilse gezgin stratejiye düşer (composition — Decorator benzeri geri dönüş).
    /// </summary>
    public sealed class ChaseStrategy : IMovementStrategy, ITrackingStrategy
    {
        private readonly int _detectionRange;
        private readonly IMovementStrategy _fallback;

        public ChaseStrategy(int detectionRange, IMovementStrategy fallback = null)
        {
            _detectionRange = detectionRange;
            _fallback = fallback ?? new RandomWanderStrategy();
        }

        public bool IsTracking(IAIAgent self, AIContext context) => PathToTarget(self, context) != null;

        public Direction NextMove(IAIAgent self, AIContext context)
        {
            var path = PathToTarget(self, context);
            return path != null ? Pathfinding.FirstStep(self.Position, path) : _fallback.NextMove(self, context);
        }

        private System.Collections.Generic.List<GridPosition> PathToTarget(IAIAgent self, AIContext context)
        {
            var target = context.Target;
            if (target == null || self.Position.DistanceTo(target.Position) > _detectionRange) return null;

            // Arama derinliği sınırlı: duvarın arkasındaki ama çok dolambaçlı oyuncu "duyulmaz".
            var path = Pathfinding.FindPath(context.Grid, self.Position, target.Position, self,
                avoid: context.Danger.IsBurning, maxDepth: _detectionRange * 2);
            return path is { Count: > 0 } ? path : null;
        }
    }
}
