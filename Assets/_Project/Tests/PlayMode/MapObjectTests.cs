using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Bombs;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using PatiPatlatma.Level;
using PatiPatlatma.MapObjects;
using PatiPatlatma.PowerUps;
using PatiPatlatma.PowerUps.Effects;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    /// <summary>
    /// Harita objeleri ve power-up'lar. Boş test haritası (Level_Test) yüklenir; nesneler bölümün kendi
    /// LevelBuilder spawn API'siyle eklenir — yani testler oyunun kullandığı kurulum yolunu kullanır.
    /// </summary>
    public class MapObjectTests : InputTestFixture
    {
        private static readonly GridPosition Spawn = new(1, 11);
        private static readonly GridPosition SafeCorner = new(13, 1);

        private Keyboard _keyboard;
        private Player _player;
        private LevelBuilder _builder;
        private BombFactory _bombs;
        private ExplosionService _explosions;
        private PowerUpFactory _powerUps;
        private readonly List<Object> _created = new();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            foreach (var o in _created) Object.Destroy(o);
            _created.Clear();
            base.TearDown();
        }

        private IEnumerator Load(string scene = "Level_Test")
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            _builder = ServiceLocator.Get<LevelLoader>().Builder;
            _player = _builder.Player;
            _bombs = ServiceLocator.Get<BombFactory>();
            _explosions = ServiceLocator.Get<ExplosionService>();
            _powerUps = ServiceLocator.Get<PowerUpFactory>();
        }

        private Bomb Detonate(GridPosition cell, int range)
        {
            var yarn = _player.Bombs.Types.First(t => t.name == "YarnBomb");
            Assert.IsTrue(_bombs.TrySpawn(yarn, cell, null, range, out var bomb));
            bomb.Detonate();
            return bomb;
        }

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        private PowerUpData PowerUpWith<T>() where T : PowerUpEffect
        {
            var data = Make<PowerUpData>();
            data.EditorConfigure(typeof(T).Name, null, Make<T>(), 1f);
            return data;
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
        public IEnumerator Level01_IsBuiltEntirelyFromLevelData()
        {
            yield return Load("Level_01");

            var level = ServiceLocator.Get<LevelLoader>().Level;
            Assert.AreEqual("Oturma Odası", level.DisplayName);
            Assert.AreEqual(Spawn, _player.Position);
            Assert.AreEqual(4, _builder.Barrels.Count);
            Assert.AreEqual(4, _builder.Portals.Count);
            Assert.Greater(_builder.Boxes.Count, 20, "Yoğunluk 0.45 ile çok sayıda kutu olmalı.");
            Assert.IsTrue(_builder.Boxes.All(b => b.Position.DistanceTo(Spawn) > 2 || _builder.Layout[b.Position] == CellKind.Box),
                "Rastgele kutular doğma noktasını kapatmamalı.");
            Assert.IsTrue(_builder.Boxes.All(b => b.Loot == level.LootTable));
            Assert.IsTrue(_builder.Grid.Model.GetCell(new GridPosition(2, 10)).IsSolidTerrain, "Kitaplık karoları statik engel.");
        }

        [UnityTest]
        public IEnumerator Box_BlocksWalking_StopsFlame_AndBreaks()
        {
            yield return Load();
            var box = _builder.SpawnBox(new GridPosition(2, 11));
            box.Configure(null);

            yield return Tap(_keyboard.dKey);
            Assert.AreEqual(Spawn, _player.Position, "Kutu yolu kesmeli.");

            _player.Teleport(SafeCorner);
            var far = _builder.SpawnBox(new GridPosition(5, 11));
            Detonate(new GridPosition(7, 11), range: 3);

            Assert.IsTrue(far.IsRemoved, "Menzildeki kutu kırılmalı.");
            Assert.IsTrue(_explosions.IsBurning(new GridPosition(5, 11)), "Kutunun hücresi yanar.");
            Assert.IsFalse(_explosions.IsBurning(new GridPosition(4, 11)), "Alev kutunun ardına geçmez.");
            Assert.IsFalse(box.IsRemoved, "Alevin ulaşmadığı kutu sağlam kalır.");
            Assert.IsTrue(_builder.Grid.Model.IsWalkable(new GridPosition(5, 11), _player), "Kırılan kutunun yeri açılır.");
        }

        [UnityTest]
        public IEnumerator BrokenBox_DropsLoot_ThatSurvivesTheSameExplosion()
        {
            yield return Load();
            _player.Teleport(SafeCorner);

            var loot = Make<LootTable>();
            var range = PowerUpWith<RangeEffect>();
            loot.EditorConfigure(1f, new[] { range });
            var cell = new GridPosition(5, 11);
            _builder.SpawnBox(cell).Configure(loot);

            Detonate(new GridPosition(3, 11), range: 2);
            yield return null;
            yield return null;

            Assert.IsTrue(_powerUps.HasPowerUpAt(cell), "Kutudan power-up çıkmalı ve aynı alevde yanmamalı.");

            yield return new WaitForSeconds(1f);
            Detonate(new GridPosition(3, 11), range: 2);
            Assert.IsFalse(_powerUps.HasPowerUpAt(cell), "Sonraki patlama yerdeki power-up'ı yakar.");
        }

        [UnityTest]
        public IEnumerator WalkingOntoPowerUp_CollectsIt()
        {
            yield return Load();
            int range = _player.Stats.Range;
            _powerUps.Spawn(PowerUpWith<RangeEffect>(), new GridPosition(2, 11));
            _powerUps.Spawn(PowerUpWith<BombCountEffect>(), new GridPosition(3, 11));

            yield return Tap(_keyboard.dKey);
            yield return Tap(_keyboard.dKey);

            Assert.AreEqual(range + 1, _player.Stats.Range);
            Assert.AreEqual(2, _player.Stats.MaxBombs);
            Assert.IsFalse(_powerUps.HasPowerUpAt(new GridPosition(2, 11)));
            Assert.IsFalse(_powerUps.HasPowerUpAt(new GridPosition(3, 11)));
        }

        [UnityTest]
        public IEnumerator Shield_AbsorbsOneHit()
        {
            yield return Load();
            _powerUps.Spawn(PowerUpWith<ShieldEffect>(), new GridPosition(2, 11));
            yield return Tap(_keyboard.dKey);
            Assert.IsTrue(_player.Stats.HasShield);

            Detonate(new GridPosition(4, 11), range: 2);
            Assert.IsTrue(_player.IsAlive, "Tasma ilk darbeyi emer.");
            Assert.IsFalse(_player.Stats.HasShield);

            yield return new WaitForSeconds(2.2f); // dokunulmazlık biter
            Detonate(new GridPosition(4, 11), range: 2);
            Assert.IsFalse(_player.IsAlive, "Kalkansız ikinci darbe bayıltır.");
        }

        [UnityTest]
        public IEnumerator Barrel_ChainExplodes_WithItsOwnRange()
        {
            yield return Load();
            _player.Teleport(SafeCorner);
            var barrel = _builder.SpawnBarrel(new GridPosition(5, 11));

            Detonate(new GridPosition(3, 11), range: 2);

            Assert.IsTrue(barrel.IsRemoved, "Süt kutusu patlamalı.");
            Assert.IsTrue(_explosions.IsBurning(new GridPosition(7, 11)), "Süt kutusunun kendi alevi (menzil 2) (7,11)'e ulaşır.");
            Assert.IsFalse(_explosions.IsBurning(new GridPosition(8, 11)));
        }

        [UnityTest]
        public IEnumerator Furniture_BlocksEverything_AndSurvives()
        {
            yield return Load();
            _player.Teleport(SafeCorner);
            var chair = _builder.SpawnFurniture(new GridPosition(5, 11));

            Detonate(new GridPosition(3, 11), range: 4);

            Assert.IsFalse(chair.IsRemoved);
            Assert.IsFalse(_explosions.IsBurning(new GridPosition(6, 11)));
            Assert.IsFalse(_builder.Grid.Model.IsWalkable(new GridPosition(5, 11), _player));
        }

        [UnityTest]
        public IEnumerator CatDoor_TeleportsOnArrival_AndDoesNotBounceBack()
        {
            yield return Load();
            var entry = new GridPosition(3, 11);
            var exit = new GridPosition(13, 1);
            _builder.SpawnPortalPair(entry, exit, 0);
            _player.Teleport(new GridPosition(2, 11));

            yield return Tap(_keyboard.dKey);
            Assert.AreEqual(exit, _player.Position, "Kapıya varınca eşine ışınlanır.");

            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(exit, _player.Position, "Eşinde beklerken geri gönderilmez.");

            yield return Tap(_keyboard.aKey);
            Assert.AreEqual(new GridPosition(12, 1), _player.Position);
            yield return Tap(_keyboard.dKey);
            Assert.AreEqual(entry, _player.Position, "Çıkıp yeniden girince geri döner.");
        }
    }
}
