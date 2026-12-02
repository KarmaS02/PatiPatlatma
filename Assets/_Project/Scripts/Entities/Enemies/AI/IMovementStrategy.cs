using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Entities.Enemies.AI
{
    /// <summary>Strateji açısından bir düşman: konumu, baktığı yön ve yürünebilirlik sorgusundaki kimliği.</summary>
    public interface IAIAgent : IGridOccupant
    {
        Direction Facing { get; }
    }

    /// <summary>Düşmanın bir sonraki adımı (Strategy). Yeni davranış = yeni sınıf; Enemy değişmez.</summary>
    public interface IMovementStrategy
    {
        Direction NextMove(IAIAgent self, AIContext context);
    }

    /// <summary>
    /// Bir hedefi kovalayabilen stratejiler için ek yetenek (ISP: gezgin strateji bunu uygulamak zorunda değil).
    /// Beyin bunu Devriye ↔ Kovalama durum geçişi için kullanır.
    /// </summary>
    public interface ITrackingStrategy
    {
        bool IsTracking(IAIAgent self, AIContext context);
    }
}
