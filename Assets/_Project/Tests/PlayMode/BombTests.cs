using System.Collections;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    /// <summary>
    /// Level_Test üzerinde gerçek bomba senaryoları. Oyuncu (1,11)'de doğar; 11. satır sütunsuz bir koridordur.
    /// Bomba tipleri oyuncunun çantasından adıyla alınır.
    /// </summary>
    public class BombTests : InputTestFixture
    {
        private static readonly GridPosition Spawn = new(1, 11);
        private Keyboard _keyboard;
        private Player _player;
        private GridManager _grid;
        private BombFactory _factory;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        private IEnumerator LoadLevel()
        {
            yield return SceneManager.LoadSceneAsync("Level_Test", LoadSceneMode.Single);
            yield return null;
            _player = Object.FindAnyObjectByType<Player>();
            _grid = ServiceLocator.Get<GridManager>();
            _factory = ServiceLocator.Get<BombFactory>();
        }

        private BombData DataFor(string id) => _player.Bombs.Types.First(t => t.name == id);

        private Bomb SpawnBomb(string id, GridPosition cell, int range = 2)
        {
            Assert.IsTrue(_factory.TrySpawn(DataFor(id), cell, null, range, out var bomb), $"{id} {cell} konumuna kurulamadı.");
            return bomb;
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            yield return null;
            Release(key);
            yield return new WaitForSeconds(0.4f);
        }

        [UnityTest]
        public IEnumerator PlayerHasAllFourBombTypes_AndSpaceCycles()
        {
            yield return LoadLevel();

            Assert.AreEqual(4, _player.Bombs.Types.Count);
            Assert.AreEqual("YarnBomb", _player.Bombs.Current.name);

            yield return Tap(_keyboard.qKey);
            Assert.AreEqual("IceFish", _player.Bombs.Current.name);
        }

        [UnityTest]
        public IEnumerator PlacedBomb_ExplodesAfterFuse_AndKillsPlayerInRange()
        {
            yield return LoadLevel();

            yield return Tap(_keyboard.spaceKey);
            Assert.IsTrue(_factory.HasBombAt(Spawn), "Space oyuncunun hücresine bomba bırakmalı.");
            Assert.AreEqual(1, _player.Bombs.ActiveCount);

            yield return new WaitForSeconds(2.6f);

            Assert.IsFalse(_factory.HasBombAt(Spawn), "Bomba patlayıp kaybolmalı.");
            Assert.IsFalse(_player.IsAlive, "Menzilde duran kedi bayılmalı.");
            Assert.AreEqual(0, _player.Bombs.ActiveCount, "Patlayınca bomba hakkı geri gelmeli.");
        }

        [UnityTest]
        public IEnumerator OwnBomb_IsPassableUntilLeft_ThenBlocks_AndPlayerSurvivesOutOfRange()
        {
            yield return LoadLevel();

            yield return Tap(_keyboard.spaceKey);
            yield return Tap(_keyboard.dKey);
            Assert.AreEqual(Spawn.Step(Direction.Right), _player.Position, "Kendi bombasından çıkabilmeli.");

            yield return Tap(_keyboard.aKey);
            Assert.AreEqual(Spawn.Step(Direction.Right), _player.Position, "Çıktıktan sonra bomba yolu kesmeli.");

            _player.Teleport(new GridPosition(5, 9)); // menzil dışı güvenli köşe
            yield return new WaitForSeconds(2.6f);

            Assert.IsTrue(_player.IsAlive);
            Assert.IsTrue(_player.Bombs.CanPlace);
        }

        [UnityTest]
        public IEnumerator Explosion_ChainsIntoBombInRange()
        {
            yield return LoadLevel();
            _player.Teleport(new GridPosition(13, 1));

            var first = SpawnBomb("YarnBomb", new GridPosition(3, 11));
            var second = SpawnBomb("YarnBomb", new GridPosition(5, 11));
            var third = SpawnBomb("YarnBomb", new GridPosition(9, 11)); // menzil dışı

            first.Detonate();
            yield return null;

            Assert.IsTrue(second.HasExploded, "Menzildeki bomba zincirleme patlamalı.");
            Assert.IsFalse(third.HasExploded);
            Assert.IsTrue(ServiceLocator.Get<ExplosionService>().IsBurning(new GridPosition(7, 11)), "İkinci patlamanın alevi yanmalı.");
        }

        [UnityTest]
        public IEnumerator IceBomb_FreezesInsteadOfKilling()
        {
            yield return LoadLevel();
            SpawnBomb("IceFish", new GridPosition(2, 11)).Detonate();
            yield return null;

            Assert.IsTrue(_player.IsAlive);
            Assert.IsTrue(_player.IsFrozen);

            Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.5f);
            Release(_keyboard.dKey);
            Assert.AreEqual(Spawn, _player.Position, "Donmuş kedi hareket edemez.");
        }

        [UnityTest]
        public IEnumerator MouseTrap_TriggersWhenSteppedOnAfterArming()
        {
            yield return LoadLevel();
            var trap = (Mine)SpawnBomb("MouseTrap", new GridPosition(3, 11), range: 1);
            _player.Teleport(new GridPosition(2, 11));

            Assert.IsFalse(trap.IsArmed);
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(trap.IsArmed);
            Assert.IsFalse(trap.HasExploded, "Kapan fitille patlamaz.");

            yield return Tap(_keyboard.dKey);

            Assert.IsTrue(trap.HasExploded, "Üstüne basınca patlamalı.");
            Assert.IsFalse(_player.IsAlive);
        }

        [UnityTest]
        public IEnumerator KickPowerUp_SlidesBombUntilWall()
        {
            yield return LoadLevel();
            _player.Stats.EnableKick();
            _player.Teleport(new GridPosition(2, 11));
            var bomb = SpawnBomb("YarnBomb", new GridPosition(3, 11));

            yield return Tap(_keyboard.dKey);
            yield return new WaitForSeconds(1.3f);

            Assert.AreEqual(new GridPosition(13, 11), bomb.Position, "Tekmelenen bomba duvara kadar kaymalı.");
            Assert.AreEqual(new GridPosition(2, 11), _player.Position, "Tekmeleyen kedi yerinde kalır.");
        }
    }
}
