using PatiPatlatma.Bombs.Effects;
using PatiPatlatma.Bombs.Patterns;

namespace PatiPatlatma.Bombs
{
    /// <summary>Donmuş balık: artı patlaması ama canlıları öldürmek yerine dondurur.</summary>
    public sealed class IceBomb : FusedBomb
    {
        private static readonly CrossPattern Pattern = new();

        protected override IExplosionPattern CreatePattern() => Pattern;

        protected override ExplosionEffect CreateEffect() => new FreezeEffect(Data.FreezeDuration);
    }
}
