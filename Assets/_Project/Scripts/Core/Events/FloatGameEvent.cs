using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>Ondalık kanal (kalan süre).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Float Event", fileName = "FloatGameEvent")]
    public sealed class FloatGameEvent : GameEvent<float> { }
}
