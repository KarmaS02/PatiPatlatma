using NUnit.Framework;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Tests.EditMode
{
    public class DirectionResolverTests
    {
        [Test]
        public void NoInput_GivesNone()
        {
            var r = new DirectionResolver();
            r.Update(Vector2.zero);
            Assert.AreEqual(Direction.None, r.Primary);
            Assert.AreEqual(Direction.None, r.Secondary);
        }

        [Test]
        public void LatestPressedDirection_IsPrimary_PreviousIsSecondary()
        {
            var r = new DirectionResolver();
            r.Update(new Vector2(0, 1));       // yukarı
            r.Update(new Vector2(1, 1));       // + sağ

            Assert.AreEqual(Direction.Right, r.Primary);
            Assert.AreEqual(Direction.Up, r.Secondary);
        }

        [Test]
        public void ReleasingPrimary_FallsBackToStillHeldDirection()
        {
            var r = new DirectionResolver();
            r.Update(new Vector2(0, 1));
            r.Update(new Vector2(1, 1));
            r.Update(new Vector2(0, 1));       // sağ bırakıldı

            Assert.AreEqual(Direction.Up, r.Primary);
            Assert.AreEqual(Direction.None, r.Secondary);
        }

        [Test]
        public void SmallStickNoise_IsIgnored()
        {
            var r = new DirectionResolver();
            r.Update(new Vector2(0.2f, -0.1f));
            Assert.AreEqual(Direction.None, r.Primary);
        }
    }

    public class PlayerStatsTests
    {
        private PlayerConfig _config;

        [SetUp] public void SetUp() => _config = PlayerConfig.CreateRuntime(speed: 4f, bombs: 1, range: 2);
        [TearDown] public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void StartsFromConfig()
        {
            var s = new PlayerStats(_config);
            Assert.AreEqual(4f, s.Speed);
            Assert.AreEqual(1, s.MaxBombs);
            Assert.AreEqual(2, s.Range);
            Assert.IsFalse(s.HasShield);
            Assert.IsFalse(s.CanKick);
        }

        [Test]
        public void Speed_IsClampedToConfigMax()
        {
            var s = new PlayerStats(_config);
            s.AddSpeed(100f);
            Assert.AreEqual(_config.MaxMoveSpeed, s.Speed);
        }

        [Test]
        public void Bombs_NeverDropBelowOne()
        {
            var s = new PlayerStats(_config);
            s.AddBombs(-5);
            Assert.AreEqual(1, s.MaxBombs);
        }

        [Test]
        public void Changes_RaiseChangedEvent()
        {
            var s = new PlayerStats(_config);
            int raised = 0;
            s.Changed += _ => raised++;

            s.AddRange(1);
            s.EnableKick();

            Assert.AreEqual(2, raised);
            Assert.AreEqual(3, s.Range);
            Assert.IsTrue(s.CanKick);
        }
    }
}
