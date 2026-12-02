using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Data;
using PatiPatlatma.Editor.AssetGeneration;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using PatiPatlatma.Level;
using PatiPatlatma.PowerUps;
using PatiPatlatma.PowerUps.Effects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatiPatlatma.Tests.EditMode
{
    public class LevelLayoutTests
    {
        private const string Small =
            "WWWWW\n" +
            "WP.aW\n" +
            "W#x.W\n" +
            "Wao_W\n" +
            "WWWWW";

        [Test]
        public void Parse_FirstTextRowIsTop()
        {
            var layout = LevelLayout.Parse(Small);

            Assert.AreEqual(5, layout.Width);
            Assert.AreEqual(5, layout.Height);
            Assert.AreEqual(new GridPosition(1, 3), layout.PlayerSpawn, "P ikinci metin satırında → y = 3.");
            Assert.AreEqual(CellKind.Bookshelf, layout[new GridPosition(1, 2)]);
            Assert.AreEqual(CellKind.Box, layout[new GridPosition(2, 2)]);
            Assert.AreEqual(CellKind.Barrel, layout[new GridPosition(2, 1)]);
            Assert.AreEqual(CellKind.ClearFloor, layout[new GridPosition(3, 1)]);
            Assert.AreEqual(CellKind.Border, layout[new GridPosition(0, 0)]);
        }

        [Test]
        public void Parse_PairsPortalsByLetter()
        {
            var layout = LevelLayout.Parse(Small);

            Assert.AreEqual(1, layout.PortalPairs.Count);
            var ends = new[] { layout.PortalPairs[0].A, layout.PortalPairs[0].B };
            CollectionAssert.AreEquivalent(new[] { new GridPosition(3, 3), new GridPosition(1, 1) }, ends);
        }

        [Test]
        public void Parse_ToleratesWindowsLineEndingsAndBlankLines()
        {
            var layout = LevelLayout.Parse("\r\n" + Small.Replace("\n", "\r\n") + "\r\n\r\n");
            Assert.AreEqual(5, layout.Height);
        }

        [TestCase("WWW\nWP\nWWW", TestName = "Parse_RaggedRows_Throws")]
        [TestCase("WWW\nW.W\nWWW", TestName = "Parse_MissingSpawn_Throws")]
        [TestCase("WWWW\nWPPW\nWWWW", TestName = "Parse_TwoSpawns_Throws")]
        [TestCase("WWWW\nWPaW\nWWWW", TestName = "Parse_UnpairedPortal_Throws")]
        [TestCase("WWWW\nWP?W\nWWWW", TestName = "Parse_UnknownChar_Throws")]
        public void Parse_InvalidMaps_Throw(string map)
        {
            Assert.Throws<FormatException>(() => LevelLayout.Parse(map));
        }

        [Test]
        public void RandomBoxes_AreDeterministic_OnlyOnFloor_AndKeepSpawnClear()
        {
            var layout = LevelLayout.Parse(LevelAssetGenerator.FirstLayout);

            var a = layout.RandomBoxCells(0.6f, 42, 2);
            var b = layout.RandomBoxCells(0.6f, 42, 2);

            CollectionAssert.AreEqual(a, b, "Aynı tohum aynı haritayı vermeli.");
            Assert.IsTrue(a.All(c => layout[c] == CellKind.Floor));
            Assert.IsTrue(a.All(c => c.DistanceTo(layout.PlayerSpawn) > 2));
            Assert.Greater(a.Count, 0);
        }

        [Test]
        public void RandomBoxes_DensityBounds()
        {
            var layout = LevelLayout.Parse(LevelAssetGenerator.FirstLayout);
            Assert.AreEqual(0, layout.RandomBoxCells(0f, 1, 0).Count);

            int eligible = layout.CellsOf(CellKind.Floor).Count(c => c.DistanceTo(layout.PlayerSpawn) > 1);
            Assert.AreEqual(eligible, layout.RandomBoxCells(1f, 1, 1).Count);
        }

        [Test]
        public void GeneratedLevels_ParseAndHaveThemesAndBombs()
        {
            foreach (var id in new[] { LevelAssetGenerator.TestLevelId, LevelAssetGenerator.FirstLevelId })
            {
                var level = LevelAssetGenerator.LoadLevel(id);
                Assert.IsNotNull(level, $"{id} üretilmemiş.");
                Assert.DoesNotThrow(() => level.ParseLayout());
                Assert.IsNotNull(level.Theme);
                Assert.IsNotNull(level.Theme.Player);
                Assert.AreEqual(4, level.AllowedBombTypes.Length);
            }
        }
    }

    public class LootTableTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        private PowerUpData PowerUp(float weight)
        {
            var d = Make<PowerUpData>();
            d.EditorConfigure("x", null, null, weight);
            return d;
        }

        [Test]
        public void Roll_RespectsDropChance()
        {
            var a = PowerUp(1f);
            var loot = Make<LootTable>();
            loot.EditorConfigure(0.3f, new[] { a });

            Assert.AreSame(a, loot.Roll(0.29f, 0.5f));
            Assert.IsNull(loot.Roll(0.3f, 0.5f));
        }

        [Test]
        public void Roll_PicksByWeight()
        {
            var light = PowerUp(1f);
            var heavy = PowerUp(3f);
            var loot = Make<LootTable>();
            loot.EditorConfigure(1f, new[] { light, heavy });

            Assert.AreSame(light, loot.Roll(0f, 0.0f));
            Assert.AreSame(light, loot.Roll(0f, 0.24f));
            Assert.AreSame(heavy, loot.Roll(0f, 0.26f));
            Assert.AreSame(heavy, loot.Roll(0f, 1f), "Üst sınır kenar durumu son öğeyi vermeli.");
        }

        [Test]
        public void Roll_EmptyOrZeroWeight_GivesNothing()
        {
            var loot = Make<LootTable>();
            loot.EditorConfigure(1f, Array.Empty<PowerUpData>());
            Assert.IsNull(loot.Roll(0f, 0.5f));

            loot.EditorConfigure(1f, new[] { PowerUp(0f) });
            Assert.IsNull(loot.Roll(0f, 0.5f));
        }
    }

    public class PowerUpEffectTests
    {
        private PlayerConfig _config;
        private PlayerStats _stats;
        private readonly List<Object> _created = new();

        [SetUp]
        public void SetUp()
        {
            _config = PlayerConfig.CreateRuntime();
            _created.Add(_config);
            _stats = new PlayerStats(_config);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private void Apply<T>() where T : PowerUpEffect
        {
            var effect = ScriptableObject.CreateInstance<T>();
            _created.Add(effect);
            effect.Apply(_stats);
        }

        [Test]
        public void Speed_Increases_ButIsCapped()
        {
            float before = _stats.Speed;
            Apply<SpeedEffect>();
            Assert.Greater(_stats.Speed, before);

            for (int i = 0; i < 20; i++) Apply<SpeedEffect>();
            Assert.AreEqual(_config.MaxMoveSpeed, _stats.Speed, 1e-4f);
        }

        [Test]
        public void BombCount_And_Range_IncreaseByOne()
        {
            int bombs = _stats.MaxBombs, range = _stats.Range;
            Apply<BombCountEffect>();
            Apply<RangeEffect>();
            Assert.AreEqual(bombs + 1, _stats.MaxBombs);
            Assert.AreEqual(range + 1, _stats.Range);
        }

        [Test]
        public void Shield_And_Kick_AreGranted_AndRaiseChanged()
        {
            int changes = 0;
            _stats.Changed += _ => changes++;

            Apply<ShieldEffect>();
            Apply<KickEffect>();

            Assert.IsTrue(_stats.HasShield);
            Assert.IsTrue(_stats.CanKick);
            Assert.AreEqual(2, changes);
        }
    }
}
