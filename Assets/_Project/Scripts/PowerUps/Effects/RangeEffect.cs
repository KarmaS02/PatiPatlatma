using PatiPatlatma.Entities.Players;
using UnityEngine;

namespace PatiPatlatma.PowerUps.Effects
{
    /// <summary>Süt kasesi: patlama menzilini artırır.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Power-Up Effects/RangeEffect", fileName = "RangeEffect")]
    public sealed class RangeEffect : PowerUpEffect
    {
        [SerializeField, Min(1)] private int amount = 1;

        public override void Apply(PlayerStats stats) => stats.AddRange(amount);
    }
}
