using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Bombs.Effects
{
    /// <summary>
    /// Patlama alevinin içindeki canlıya ne yapacağı (Strategy). Alev sürdüğü sürece her karede uygulanır;
    /// tekrar tekrar hasarı hedefin kendi koruma süresi (invulnerability) engeller.
    /// </summary>
    public abstract class ExplosionEffect
    {
        public abstract ExplosionVisual Visual { get; }
        public abstract void ApplyTo(IGridOccupant target, GridPosition origin, object source);
    }

    /// <summary>Standart ve lazer bombası: hasar verir.</summary>
    public sealed class DamageEffect : ExplosionEffect
    {
        private readonly int _damage;
        private readonly ExplosionVisual _visual;

        public DamageEffect(int damage, ExplosionVisual visual)
        {
            _damage = damage;
            _visual = visual;
        }

        public override ExplosionVisual Visual => _visual;

        public override void ApplyTo(IGridOccupant target, GridPosition origin, object source)
        {
            if (target is IDamageable { IsAlive: true } damageable)
                damageable.TakeDamage(new DamageInfo(_damage, origin, source));
        }
    }

    /// <summary>Donmuş balık: öldürmez, dondurur.</summary>
    public sealed class FreezeEffect : ExplosionEffect
    {
        private readonly float _duration;

        public FreezeEffect(float duration) => _duration = duration;

        public override ExplosionVisual Visual => ExplosionVisual.Ice;

        public override void ApplyTo(IGridOccupant target, GridPosition origin, object source)
        {
            if (target is IFreezable { IsFrozen: false } freezable) freezable.Freeze(_duration);
        }
    }
}
