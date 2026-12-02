using PatiPatlatma.Bombs.Effects;
using PatiPatlatma.Bombs.Patterns;
using PatiPatlatma.Grid;

namespace PatiPatlatma.Bombs
{
    /// <summary>Bir patlama isteği: nereden, ne kadar, hangi şekilde, ne etkiyle.</summary>
    public sealed class ExplosionRequest
    {
        public GridPosition Origin { get; }
        public int Range { get; }
        public IExplosionPattern Pattern { get; }
        public ExplosionEffect Effect { get; }
        public object Source { get; }

        public ExplosionRequest(GridPosition origin, int range, IExplosionPattern pattern, ExplosionEffect effect, object source)
        {
            Origin = origin;
            Range = range;
            Pattern = pattern;
            Effect = effect;
            Source = source;
        }
    }
}
