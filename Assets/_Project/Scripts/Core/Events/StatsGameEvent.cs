using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>Oyuncu güçlerinin değiştirilemez anlık görüntüsü; HUD Player sınıfını tanımaz.</summary>
    public readonly struct PlayerStatsSnapshot
    {
        public readonly int MaxBombs;
        public readonly int ActiveBombs;
        public readonly int Range;
        public readonly float Speed;
        public readonly bool HasShield;
        public readonly bool CanKick;

        public PlayerStatsSnapshot(int maxBombs, int activeBombs, int range, float speed, bool hasShield, bool canKick)
        {
            MaxBombs = maxBombs;
            ActiveBombs = activeBombs;
            Range = range;
            Speed = speed;
            HasShield = hasShield;
            CanKick = canKick;
        }

        public int AvailableBombs => Mathf.Max(0, MaxBombs - ActiveBombs);
    }

    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Stats Event", fileName = "StatsGameEvent")]
    public sealed class StatsGameEvent : GameEvent<PlayerStatsSnapshot> { }
}
