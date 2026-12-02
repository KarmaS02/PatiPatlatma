namespace PatiPatlatma.Interfaces
{
    /// <summary>Hücresine biri girdiğinde tetiklenen nesneler (fare kapanı, power-up, kedi kapısı).</summary>
    public interface IStepTrigger
    {
        void OnEntered(IGridOccupant visitor);
    }
}
