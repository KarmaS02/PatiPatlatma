using PatiPatlatma.Entities.Players;
using UnityEngine;

namespace PatiPatlatma.PowerUps.Effects
{
    /// <summary>Çıngıraklı tasma: bir sonraki hasarı emen kalkan verir (birikmez).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Power-Up Effects/ShieldEffect", fileName = "ShieldEffect")]
    public sealed class ShieldEffect : PowerUpEffect
    {
        public override void Apply(PlayerStats stats) => stats.SetShield(true);
    }
}
