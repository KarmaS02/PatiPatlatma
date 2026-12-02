using PatiPatlatma.Grid;

namespace PatiPatlatma.Interfaces
{
    /// <summary>Patlamanın vurduğu hücredeki nesneye verilen bilgi.</summary>
    public readonly struct ExplosionContext
    {
        public readonly GridPosition Cell;
        public readonly GridPosition Origin;
        public readonly object Source;

        public ExplosionContext(GridPosition cell, GridPosition origin, object source)
        {
            Cell = cell;
            Origin = origin;
            Source = source;
        }
    }

    /// <summary>
    /// Patlamaya özel tepki veren nesneler (bomba → zincirleme patlar, kutu → kırılır, varil → patlar).
    /// Patlama sistemi hepsine aynı çağrıyı yapar; davranış nesneye göre değişir (polymorphism).
    /// </summary>
    public interface IExplodable
    {
        void OnExplosionHit(ExplosionContext context);
    }
}
