using System.Collections;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Enemies;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using PatiPatlatma.Level;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    /// <summary>
    /// Düşmanlar boş test haritasında (Level_Test) bölümün kendi spawn yoluyla doğurulur.
    /// Oyuncu (1,11)'de; 11. satır sütunsuz bir koridordur.
    /// </summary>
    public class EnemyTests : InputTestFixture
    {
        private static readonly GridPosition Spawn = new(1, 11);

        private LevelBuilder _builder;
        private LevelData _level;
        private Player _player;
        private BombFactory _bombs;

        private IEnumerator Load(string scene = "Level_Test")
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            var loader = ServiceLocator.Get<LevelLoader>();
            _builder = loader.Builder;
            _level = loader.Level;
            _player = _builder.Player;
            _bombs = ServiceLocator.Get<BombFactory>();
        }

        private EnemyData Data(string id) => _level.EnemyRoster.First(e => e.name == id);

        private T SpawnEnemy<T>(string id, GridPosition cell) where T : Enemy => (T)_builder.SpawnEnemy(Data(id), cell);

        private Bomb Detonate(string bombId, GridPosition cell, int range)
        {
            var data = _player.Bombs.Types.First(t => t.name == bombId);
            Assert.IsTrue(_bombs.TrySpawn(data, cell, null, range, out var bomb));
            bomb.Detonate();
            return bomb;
        }

        [UnityTest]
        public IEnumerator Level01_SpawnsRosterFromDigits()
        {
            yield return Load("Level_01");

            Assert.AreEqual(4, _builder.Enemies.Count);
            Assert.AreEqual(2, _builder.Enemies.OfType<WandererEnemy>().Count());
            Assert.AreEqual(1, _builder.Enemies.OfType<ChaserEnemy>().Count());
            Assert.AreEqual(1, _builder.Enemies.OfType<BomberEnemy>().Count());
            Assert.IsTrue(_builder.Enemies.All(e => e.IsAlive && e.Brain.Current != null));
        }

        [UnityTest]
        public IEnumerator Wanderer_MovesAround()
        {
            yield return Load();
            _player.Teleport(new GridPosition(13, 1));
            var robot = SpawnEnemy<WandererEnemy>("RobotVacuum", new GridPosition(7, 11));

            yield return new WaitForSeconds(1.5f);

            Assert.AreNotEqual(new GridPosition(7, 11), robot.Position);
            Assert.IsFalse(_builder.Grid.Model.GetCell(robot.Position).IsSolidTerrain);
        }

        [UnityTest]
        public IEnumerator Chaser_SeesPlayer_SpeedsUp_AndCatchesThem()
        {
            yield return Load();
            var dog = SpawnEnemy<ChaserEnemy>("Dog", new GridPosition(7, 11));
            yield return null;
            yield return null;

            Assert.AreEqual("Chase", dog.Brain.Current.Name, "Menzildeki oyuncuyu fark etmeli.");
            Assert.AreEqual(dog.Data.ChaseSpeedMultiplier, dog.SpeedMultiplier, 1e-4f);

            float t = 0f;
            while (_player.IsAlive && t < 4f)
            {
                t += Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(_player.IsAlive, "Köpek yakalayınca temas hasarı vermeli.");
        }

        [UnityTest]
        public IEnumerator Chaser_OutOfRange_Patrols()
        {
            yield return Load();
            _player.Teleport(new GridPosition(13, 1));
            var dog = SpawnEnemy<ChaserEnemy>("Dog", new GridPosition(1, 11));
            yield return null;
            yield return null;
            Assert.AreEqual("Patrol", dog.Brain.Current.Name);
        }

        [UnityTest]
        public IEnumerator Explosion_KillsEnemy_ThenItDespawns_AndFactoryReportsAllDefeated()
        {
            yield return Load();
            _player.Teleport(new GridPosition(13, 1));
            var robot = SpawnEnemy<WandererEnemy>("RobotVacuum", new GridPosition(7, 11));
            var factory = ServiceLocator.Get<EnemyFactory>();
            bool allDefeated = false;
            Enemy died = null;
            factory.AllEnemiesDefeated += () => allDefeated = true;
            Enemy.AnyDied += OnDied;
            void OnDied(Enemy e) => died = e;

            Detonate("YarnBomb", robot.Position, range: 1);
            Enemy.AnyDied -= OnDied;

            Assert.IsFalse(robot.IsAlive);
            Assert.AreSame(robot, died);
            Assert.IsTrue(allDefeated);

            yield return null;
            Assert.AreEqual("Dead", robot.Brain.Current.Name);
            yield return new WaitForSeconds(robot.Data.DespawnDelay + 0.2f);
            Assert.IsTrue(robot == null, "Bayılma karesinden sonra sahneden kalkmalı.");
        }

        [UnityTest]
        public IEnumerator IceFish_FreezesEnemy_WhichIsHarmlessUntilThaw()
        {
            yield return Load();
            var dog = SpawnEnemy<ChaserEnemy>("Dog", new GridPosition(5, 11));
            var cell = dog.Position;
            Detonate("IceFish", cell, range: 1);
            yield return null;

            Assert.AreEqual("Frozen", dog.Brain.Current.Name);
            Assert.IsTrue(dog.IsAlive, "Buz öldürmez.");

            _player.Teleport(cell); // donmuş köpeğin üstüne bas
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(cell, dog.Position, "Donmuş düşman hareket etmez.");
            Assert.IsTrue(_player.IsAlive, "Donmuş düşman temas hasarı vermez.");

            _player.Teleport(new GridPosition(13, 1));
            yield return new WaitForSeconds(2.5f);
            Assert.AreNotEqual("Frozen", dog.Brain.Current.Name, "Süre bitince çözülür.");
        }

        [UnityTest]
        public IEnumerator Bomber_BombsTowardPlayer_AndEscapesItsOwnBomb()
        {
            yield return Load();
            _player.MakeInvulnerable(30f); // oyuncu hedef olarak kalsın
            var rival = SpawnEnemy<BomberEnemy>("RivalCat", new GridPosition(7, 11));

            bool placed = false;
            float t = 0f;
            while (t < 7f)
            {
                placed |= rival.ActiveBombs > 0;
                t += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(placed, "Oyuncuya yaklaşıp bomba bırakmalı.");
            Assert.IsTrue(rival.IsAlive, "Kendi bombasından kaçmalı (tehlike haritası).");
        }
    }
}
