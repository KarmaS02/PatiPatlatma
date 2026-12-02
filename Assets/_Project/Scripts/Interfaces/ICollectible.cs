using PatiPatlatma.Entities.Players;

namespace PatiPatlatma.Interfaces
{
    /// <summary>Oyuncunun üstüne basarak topladığı nesneler (power-up'lar).</summary>
    public interface ICollectible
    {
        void Collect(Player collector);
    }
}
