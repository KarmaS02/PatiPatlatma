using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Entities.Enemies.AI;
using PatiPatlatma.Entities.Enemies.AI.Strategies;
using UnityEngine;

namespace PatiPatlatma.Entities.Enemies
{
    /// <summary>
    /// Rakip mor sokak kedisi: oyuncuyla aynı BombFactory'yi kullanarak bomba bırakır ve kendi bombasından kaçar.
    /// Aynı anda tek bomba, bombalar arasında bekleme süresi.
    /// </summary>
    public sealed class BomberEnemy : Enemy
    {
        private BomberStrategy _bomber;
        private BombFactory _factory;
        private int _activeBombs;
        private float _nextBombTime;

        public int ActiveBombs => _activeBombs;

        protected override IMovementStrategy CreateStrategy() =>
            _bomber = new BomberStrategy(Data.DetectionRange, Data.BombRange);

        protected override void BeforeMove()
        {
            if (_activeBombs > 0 || Time.time < _nextBombTime || Data.BombData == null) return;
            if (!_bomber.ShouldPlaceBomb(this, Context)) return;

            if (_factory == null) _factory = ServiceLocator.Get<BombFactory>();
            if (!_factory.TrySpawn(Data.BombData, Position, this, Data.BombRange, out var bomb)) return;

            _activeBombs++;
            bomb.Finished += _ => _activeBombs--;
            _nextBombTime = Time.time + Data.BombCooldown;
            Context.InvalidateDanger(); // kendi bombası hemen tehlike haritasına girsin: aynı karede kaçmaya başlar
        }
    }
}
