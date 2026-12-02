using PatiPatlatma.Entities.Players;
using UnityEngine;

namespace PatiPatlatma.PowerUps
{
    /// <summary>
    /// Bir power-up'ın oyuncuya ne yaptığı (Strategy + veri aynı asset'te). Asset salt-okunurdur;
    /// değişen durum her zaman oyuncunun <see cref="PlayerStats"/> nesnesindedir.
    /// </summary>
    public abstract class PowerUpEffect : ScriptableObject
    {
        public abstract void Apply(PlayerStats stats);
    }
}
