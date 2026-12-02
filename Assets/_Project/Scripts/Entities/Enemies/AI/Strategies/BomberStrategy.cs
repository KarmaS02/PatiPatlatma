using System.Collections.Generic;
using System.Linq;
using PatiPatlatma.Bombs.Patterns;
using PatiPatlatma.Grid;
using PatiPatlatma.MapObjects;

namespace PatiPatlatma.Entities.Enemies.AI.Strategies
{
    /// <summary>
    /// Rakip sokak kedisi: oyuncu gibi düşünür.
    /// 1) Tehlikedeyse (alev ya da bomba menzili) en yakın güvenli hücreye kaçar.
    /// 2) Tehlikeli hücrelere asla bilerek girmez.
    /// 3) Oyuncuyu ya da kırılabilir bir nesneyi vuracaksa ve ardından kaçış yolu varsa bomba bırakır.
    /// 4) Oyuncu menzildeyse ona yaklaşır, değilse güvenli gezinir.
    /// </summary>
    public sealed class BomberStrategy : IMovementStrategy, ITrackingStrategy
    {
        private readonly int _detectionRange;
        private readonly int _bombRange;
        private readonly int _escapeDepth;
        private readonly IExplosionPattern _pattern = new CrossPattern();
        private readonly RandomWanderStrategy _safeWander;

        public BomberStrategy(int detectionRange, int bombRange, int escapeDepth = 5)
        {
            _detectionRange = detectionRange;
            _bombRange = bombRange;
            _escapeDepth = escapeDepth;
            _safeWander = new RandomWanderStrategy(0.3f, (ctx, p) => ctx.Danger.IsDangerous(p));
        }

        public bool IsInDanger(IAIAgent self, AIContext context) => context.Danger.IsDangerous(self.Position);

        public bool IsTracking(IAIAgent self, AIContext context) =>
            context.Target != null && self.Position.DistanceTo(context.Target.Position) <= _detectionRange;

        public Direction NextMove(IAIAgent self, AIContext context)
        {
            var danger = context.Danger;

            if (danger.IsDangerous(self.Position))
            {
                var escape = Pathfinding.FindNearest(context.Grid, self.Position, self,
                    p => !danger.IsDangerous(p), avoid: danger.IsBurning);
                return Pathfinding.FirstStep(self.Position, escape);
            }

            if (IsTracking(self, context))
            {
                var path = Pathfinding.FindPath(context.Grid, self.Position, context.Target.Position, self,
                    avoid: danger.IsDangerous, maxDepth: _detectionRange * 2);
                if (path is { Count: > 0 }) return Pathfinding.FirstStep(self.Position, path);
            }

            return _safeWander.NextMove(self, context);
        }

        /// <summary>Şimdi bulunduğu hücreye bomba bırakmak hem işe yarar hem de hayatta kalınabilir mi?</summary>
        public bool ShouldPlaceBomb(IAIAgent self, AIContext context)
        {
            var danger = context.Danger;
            if (danger.IsDangerous(self.Position)) return false; // önce kaç

            var blast = _pattern.GetCells(context.Grid, self.Position, _bombRange).Select(c => c.Position).ToHashSet();
            if (!WouldHitSomething(blast, context)) return false;

            return CanEscape(self, context, blast);
        }

        private static bool WouldHitSomething(HashSet<GridPosition> blast, AIContext context)
        {
            if (context.Target != null && blast.Contains(context.Target.Position)) return true;

            foreach (var cell in blast)
                if (context.Grid.GetOccupants<DestructibleBlock>(cell).Any() || context.Grid.GetOccupants<ExplosiveBarrel>(cell).Any())
                    return true;
            return false;
        }

        /// <summary>Hayali bombanın alanı dışında, başka tehlikede de olmayan bir hücreye kısa bir yol var mı?</summary>
        public bool CanEscape(IAIAgent self, AIContext context, ICollection<GridPosition> blast)
        {
            var danger = context.Danger;
            var path = Pathfinding.FindNearest(context.Grid, self.Position, self,
                p => !blast.Contains(p) && !danger.IsDangerous(p),
                avoid: danger.IsBurning, maxDepth: _escapeDepth);
            return path != null;
        }
    }
}
