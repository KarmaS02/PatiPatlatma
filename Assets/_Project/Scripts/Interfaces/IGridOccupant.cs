using PatiPatlatma.Grid;

namespace PatiPatlatma.Interfaces
{
    /// <summary>Grid hücresinde yer kaplayan her şey. GridModel yalnızca bu sözleşmeyi bilir.</summary>
    public interface IGridOccupant
    {
        GridPosition Position { get; }

        /// <summary>Bu nesne verilen hareket edenin hücreye girmesini engelliyor mu?
        /// (ör. bomba, kendisini bırakan oyuncuyu çıkana kadar engellemez.)</summary>
        bool BlocksMovementFor(IGridOccupant mover);

        /// <summary>Patlama bu hücrede durur mu? (Faz 2)</summary>
        bool BlocksExplosion { get; }
    }
}
