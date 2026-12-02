using PatiPatlatma.Entities.Players;
using UnityEngine;

namespace PatiPatlatma.PowerUps.Effects
{
    /// <summary>Kedi otu: yürüme hızını artırır (PlayerConfig'teki üst sınıra kadar).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Power-Up Effects/SpeedEffect", fileName = "SpeedEffect")]
    public sealed class SpeedEffect : PowerUpEffect
    {
        [SerializeField, Min(0.1f)] private float amount = 1f;

        public float Amount => amount;

        public override void Apply(PlayerStats stats) => stats.AddSpeed(amount);
    }
}
