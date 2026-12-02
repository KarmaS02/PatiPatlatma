using System;
using NUnit.Framework;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Utils;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatiPatlatma.Tests.EditMode
{
    public class ObjectPoolTests
    {
        private sealed class Item
        {
            public bool Active;
        }

        [Test]
        public void Get_ReusesReleasedItems()
        {
            int created = 0;
            var pool = new ObjectPool<Item>(() => { created++; return new Item(); }, i => i.Active = true, i => i.Active = false);

            var a = pool.Get();
            pool.Release(a);
            var b = pool.Get();

            Assert.AreSame(a, b);
            Assert.AreEqual(1, created);
            Assert.IsTrue(b.Active);
        }

        [Test]
        public void Prewarm_CreatesInactiveItems()
        {
            var pool = new ObjectPool<Item>(() => new Item(), onRelease: i => i.Active = false, prewarm: 3);
            Assert.AreEqual(3, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
        }

        [Test]
        public void DoubleRelease_Throws()
        {
            var pool = new ObjectPool<Item>(() => new Item());
            var a = pool.Get();
            pool.Release(a);
            Assert.Throws<InvalidOperationException>(() => pool.Release(a));
        }
    }

    public class BombInventoryTests
    {
        private BombData _yarn;
        private BombData _ice;

        [SetUp]
        public void SetUp()
        {
            _yarn = ScriptableObject.CreateInstance<BombData>();
            _ice = ScriptableObject.CreateInstance<BombData>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_yarn);
            Object.DestroyImmediate(_ice);
        }

        [Test]
        public void Capacity_LimitsSimultaneousBombs_AndFreesOnFinish()
        {
            int capacity = 2;
            var inv = new BombInventory(new[] { _yarn }, () => capacity);

            inv.NotifyPlaced();
            inv.NotifyPlaced();
            Assert.IsFalse(inv.CanPlace);

            inv.NotifyFinished();
            Assert.IsTrue(inv.CanPlace);

            capacity = 1; // power-up kaybı / değişimi anında yansır
            Assert.IsFalse(inv.CanPlace);
        }

        [Test]
        public void Cycle_WrapsAround_AndRaisesEvent()
        {
            var inv = new BombInventory(new[] { _yarn, _ice }, () => 1);
            BombData changedTo = null;
            inv.CurrentChanged += d => changedTo = d;

            inv.Cycle();
            Assert.AreSame(_ice, inv.Current);
            Assert.AreSame(_ice, changedTo);

            inv.Cycle();
            Assert.AreSame(_yarn, inv.Current);
        }

        [Test]
        public void EmptyInventory_CannotPlace()
        {
            var inv = new BombInventory(Array.Empty<BombData>(), () => 5);
            Assert.IsNull(inv.Current);
            Assert.IsFalse(inv.CanPlace);
        }

        [Test]
        public void Finished_NeverGoesNegative()
        {
            var inv = new BombInventory(new[] { _yarn }, () => 1);
            inv.NotifyFinished();
            Assert.AreEqual(0, inv.ActiveCount);
        }
    }
}
