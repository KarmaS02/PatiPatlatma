using System.Linq;
using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Entities.Enemies.AI
{
    /// <summary>
    /// Bölümdeki tüm düşmanların paylaştığı <see cref="AIContext"/>'i sahneye bağlar: hedefi (oyuncu) günceller ve
    /// tehlike haritasını her karede bir kez, ihtiyaç olduğunda, kurulu bombalar + yanan hücrelerden yeniden kurar.
    /// Düşmanlardan önce çalışır.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class AIService : MonoBehaviour
    {
        [SerializeField] private int randomSeed;

        private Player _player;

        public AIContext Context { get; private set; }

        private void Awake()
        {
            var grid = ServiceLocator.Get<GridManager>();
            var random = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);
            Context = new AIContext(grid.Model, random, FillDanger);
            ServiceLocator.Register(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        public void SetTarget(Player player) => _player = player;

        private void Update()
        {
            Context.Target = _player != null && _player.IsAlive ? _player : null;
            Context.InvalidateDanger();
        }

        private static void FillDanger(DangerMap map)
        {
            if (ServiceLocator.TryGet(out ExplosionService explosions)) map.AddBurning(explosions.BurningCells);
            if (!ServiceLocator.TryGet(out BombFactory bombs)) return;

            foreach (var bomb in bombs.ActiveBombs)
                map.AddThreat(bomb.PredictCells().Select(c => c.Position));
        }
    }
}
