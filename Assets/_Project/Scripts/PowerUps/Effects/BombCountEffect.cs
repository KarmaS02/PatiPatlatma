using PatiPatlatma.Entities.Players;
using UnityEngine;

namespace PatiPatlatma.PowerUps.Effects
{
    /// <summary>Ekstra yün yumağı: aynı anda kurulabilecek bomba sayısını artırır.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Power-Up Effects/BombCountEffect", fileName = "BombCountEffect")]
    public sealed class BombCountEffect : PowerUpEffect
    {
        [SerializeField, Min(1)] private int amount = 1;

        public override void Apply(PlayerStats stats) => stats.AddBombs(amount);
    }
}
