using PatiPatlatma.Bombs.Patterns;

namespace PatiPatlatma.Bombs
{
    /// <summary>Yün yumağı: klasik artı patlaması, hasar verir.</summary>
    public sealed class StandardBomb : FusedBomb
    {
        private static readonly CrossPattern Pattern = new();

        protected override IExplosionPattern CreatePattern() => Pattern;
    }
}
