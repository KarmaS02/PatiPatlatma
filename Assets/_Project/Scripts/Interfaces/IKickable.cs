using PatiPatlatma.Grid;

namespace PatiPatlatma.Interfaces
{
    /// <summary>Tekmelenince kayan nesneler (fitilli bombalar; fare kapanı hariç).</summary>
    public interface IKickable
    {
        bool CanBeKicked { get; }
        void Kick(Direction direction);
    }
}
