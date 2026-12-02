using System;
using System.Collections.Generic;
using PatiPatlatma.Grid;

namespace PatiPatlatma.Entities.Enemies.AI.Strategies
{
    /// <summary>
    /// Robot süpürge mantığı: önü açıksa çoğunlukla düz gider, ara sıra döner, çıkmaz sokak dışında geri dönmez.
    /// Yalnızca o an yanan hücrelerden kaçınır; bombaların menzilini bilmez (o yüzden bombayla avlanabilir).
    /// </summary>
    public sealed class RandomWanderStrategy : IMovementStrategy
    {
        private readonly float _turnChance;
        private readonly Func<AIContext, GridPosition, bool> _avoid;
        private readonly List<Direction> _options = new(4);

        /// <param name="turnChance">Önü açıkken yine de dönme olasılığı (kavşaklarda çeşitlilik).</param>
        /// <param name="avoid">Girilmeyecek hücre kuralı; varsayılan: yanan hücreler.</param>
        public RandomWanderStrategy(float turnChance = 0.25f, Func<AIContext, GridPosition, bool> avoid = null)
        {
            _turnChance = turnChance;
            _avoid = avoid ?? ((ctx, p) => ctx.Danger.IsBurning(p));
        }

        public Direction NextMove(IAIAgent self, AIContext context)
        {
            _options.Clear();
            foreach (var dir in DirectionExtensions.Cardinals)
            {
                var next = self.Position.Step(dir);
                if (context.Grid.IsWalkable(next, self) && !_avoid(context, next)) _options.Add(dir);
            }

            if (_options.Count == 0) return Direction.None;

            var forward = self.Facing;
            if (_options.Contains(forward) && context.Random.NextDouble() >= _turnChance) return forward;

            // Geri dönüş yalnızca başka seçenek yoksa.
            if (_options.Count > 1) _options.Remove(forward.Opposite());
            return _options[context.Random.Next(_options.Count)];
        }
    }
}
