using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>Metin kanalı (bölüm adı).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/String Event", fileName = "StringGameEvent")]
    public sealed class StringGameEvent : GameEvent<string> { }
}
