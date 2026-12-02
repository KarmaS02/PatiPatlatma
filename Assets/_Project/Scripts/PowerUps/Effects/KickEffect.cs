using PatiPatlatma.Entities.Players;
using UnityEngine;

namespace PatiPatlatma.PowerUps.Effects
{
    /// <summary>Pati: bombaları tekmeleyebilme yeteneği.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Power-Up Effects/KickEffect", fileName = "KickEffect")]
    public sealed class KickEffect : PowerUpEffect
    {
        public override void Apply(PlayerStats stats) => stats.EnableKick();
    }
}
