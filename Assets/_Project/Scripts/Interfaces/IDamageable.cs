using PatiPatlatma.Grid;

namespace PatiPatlatma.Interfaces
{
    /// <summary>Hasarın kaynağı ve miktarı. Değer tipi: kopyalanarak taşınır, değiştirilemez.</summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly GridPosition Origin;
        public readonly object Source;

        public DamageInfo(int amount, GridPosition origin, object source)
        {
            Amount = amount;
            Origin = origin;
            Source = source;
        }
    }

    /// <summary>Hasar alabilen her şey (karakterler).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(DamageInfo damage);
    }
}
