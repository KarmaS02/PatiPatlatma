using PatiPatlatma.Core.States;
using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>Oyun durumu kanalı; ekran yönlendirici (ScreenRouter) hangi paneli açacağını buradan öğrenir.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Game State Event", fileName = "GameStateGameEvent")]
    public sealed class GameStateGameEvent : GameEvent<GameStateId> { }
}
