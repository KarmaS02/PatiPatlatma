using PatiPatlatma.Bombs.Patterns;

namespace PatiPatlatma.Bombs
{
    /// <summary>Lazer işaretçi: engelleri (kutular, bombalar) delip geçen ışın.</summary>
    public sealed class PiercingBomb : FusedBomb
    {
        protected override IExplosionPattern CreatePattern() => new PiercingPattern(Data.PierceCount);
    }
}
