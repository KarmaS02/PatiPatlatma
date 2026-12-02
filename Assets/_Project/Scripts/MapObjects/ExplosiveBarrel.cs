using PatiPatlatma.Bombs;
using PatiPatlatma.Bombs.Effects;
using PatiPatlatma.Bombs.Patterns;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.MapObjects
{
    /// <summary>
    /// Süt kutusu: bir patlamaya yakalanınca kendisi de patlar (zincir). Patlamayı kendisi yaymaz;
    /// <see cref="ExplosionService"/>'e istek bırakır, kuyruk tabanlı işlemci zinciri rekürsiyonsuz yürütür.
    /// </summary>
    public sealed class ExplosiveBarrel : MapObject
    {
        [SerializeField, Min(1)] private int range = 2;
        [SerializeField, Min(0)] private int damage = 1;

        public int Range => range;

        public void Configure(int explosionRange, int explosionDamage = 1)
        {
            range = Mathf.Max(1, explosionRange);
            damage = Mathf.Max(0, explosionDamage);
        }

        public override void OnExplosionHit(ExplosionContext context) => Explode();

        public void Explode()
        {
            if (IsRemoved) return;

            var request = new ExplosionRequest(Position, range, new CrossPattern(),
                new DamageEffect(damage, ExplosionVisual.Fire), this);
            Remove(); // önce grid'den çık: kendi alevini kesmesin
            ServiceLocator.Get<ExplosionService>().RequestExplosion(request);
        }
    }
}
