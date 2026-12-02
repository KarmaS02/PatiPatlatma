using PatiPatlatma.Bombs.Patterns;
using PatiPatlatma.Entities;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// Fare kapanı: fitili yoktur. Kurulma süresinden sonra hücresine giren ilk karakterle patlar.
    /// Üzerine basılabilir (hareketi engellemez); başka bir patlama da onu tetikler (zincir).
    /// </summary>
    public sealed class Mine : Bomb, IStepTrigger
    {
        private static readonly CrossPattern Pattern = new();
        private float _armedAt;

        public bool IsArmed => !HasExploded && Time.time >= _armedAt;
        public override float Urgency => IsArmed ? 0.15f : 0f;

        public override bool BlocksMovementFor(IGridOccupant mover) => false;

        protected override void OnArmed() => _armedAt = Time.time + Data.ArmDelay;

        protected override IExplosionPattern CreatePattern() => Pattern;

        public void OnEntered(IGridOccupant visitor)
        {
            if (IsArmed && visitor is Character { IsAlive: true }) Detonate();
        }
    }
}
