namespace PatiPatlatma.Interfaces
{
    /// <summary>Buz bombasıyla dondurulabilen nesneler.</summary>
    public interface IFreezable
    {
        bool IsFrozen { get; }
        void Freeze(float duration);
    }
}
