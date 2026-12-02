using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>Tam sayı kanalı (skor, can, kalan düşman).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Int Event", fileName = "IntGameEvent")]
    public sealed class IntGameEvent : GameEvent<int> { }
}
