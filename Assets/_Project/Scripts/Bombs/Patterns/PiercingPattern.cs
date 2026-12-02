namespace PatiPatlatma.Bombs.Patterns
{
    /// <summary>Lazer işaretçi: her kolda en fazla N engeli delip geçer; statik duvarlarda yine durur.</summary>
    public sealed class PiercingPattern : CrossPattern
    {
        private readonly int _pierceCount;

        public PiercingPattern(int pierceCount) => _pierceCount = pierceCount;

        protected override bool CanPassThrough(int blockersAlreadyPassed) => blockersAlreadyPassed < _pierceCount;
    }
}
