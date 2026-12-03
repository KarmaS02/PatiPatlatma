using PatiPatlatma.Audio;
using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>
    /// "Şu ses çalınsın" kanalı. Dinleyiciler <c>replay: false</c> ile abone olur: geçmişte çalınmış bir sesi
    /// yeni açılan bir dinleyiciye tekrar çaldırmanın anlamı yok.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Sound Event", fileName = "SoundGameEvent")]
    public sealed class SoundGameEvent : GameEvent<SoundId> { }
}
