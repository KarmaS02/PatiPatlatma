using PatiPatlatma.Data;
using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>Seçili bomba tipi kanalı (HUD ikon ve adı).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Bomb Data Event", fileName = "BombDataGameEvent")]
    public sealed class BombDataGameEvent : GameEvent<BombData> { }
}
