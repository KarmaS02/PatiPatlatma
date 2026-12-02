namespace PatiPatlatma.Core
{
    /// <summary>
    /// UI'nin oyuna verebileceği komutların tamamı (Command/Facade). Ekranlar GameManager'ı değil bu arayüzü bilir;
    /// oyundan veri almak için ise yalnızca olay kanallarını dinlerler.
    /// </summary>
    public interface IGameCommands
    {
        bool HasNextLevel { get; }

        void StartNewGame();
        void TogglePause();
        void RestartLevel();
        void NextLevel();
        void QuitToMenu();
        void QuitApplication();
    }
}
