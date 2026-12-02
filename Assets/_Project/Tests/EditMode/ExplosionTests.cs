using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Bombs;
using PatiPatlatma.Bombs.Effects;
using PatiPatlatma.Bombs.Patterns;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Tests.EditMode
{
    public class ExplosionPatternTests
    {
        private GridModel _grid;
        private static readonly GridPosition Origin = new(4, 4);

        [SetUp] public void SetUp() => _grid = new GridModel(9, 9);

        private static HashSet<GridPosition> Positions(IEnumerable<ExplosionCell> cells) =>
            new(cells.Select(c => c.Position));

        [Test]
        public void Cross_OpenField_CoversCenterPlusRangeInFourDirections()
        {
            var cells = new CrossPattern().GetCells(_grid, Origin, 2);

            Assert.AreEqual(1 + 4 * 2, cells.Count);
            Assert.AreEqual(ExplosionSegment.Center, cells[0].Segment);
            CollectionAssert.IsSubsetOf(new[]
            {
                new GridPosition(4, 6), new GridPosition(4, 2), new GridPosition(2, 4), new GridPosition(6, 4),
            }, Positions(cells));
            Assert.IsFalse(Positions(cells).Contains(new GridPosition(5, 5)), "Çapraz hücreler etkilenmez.");
        }

        [Test]
        public void Cross_LastCellOfEachArm_IsEnd()
        {
            var cells = new CrossPattern().GetCells(_grid, Origin, 2);
            var ends = cells.Where(c => c.Segment == ExplosionSegment.End).ToList();

            Assert.AreEqual(4, ends.Count);
            Assert.IsTrue(ends.All(e => e.Position.DistanceTo(Origin) == 2));
        }

        [Test]
        public void Cross_StopsBeforeSolidTerrain()
        {
            _grid.SetSolidTerrain(new GridPosition(5, 4), true);
            var cells = Positions(new CrossPattern().GetCells(_grid, Origin, 3));

            Assert.IsFalse(cells.Contains(new GridPosition(5, 4)), "Duvar hücresi patlamaz.");
            Assert.IsFalse(cells.Contains(new GridPosition(6, 4)), "Duvarın arkasına geçmez.");
        }

        [Test]
        public void Cross_HitsBlockingOccupant_ThenStops()
        {
            var box = new FakeOccupant { BlocksExplosion = true };
            _grid.Register(box, new GridPosition(4, 6));

            var cells = Positions(new CrossPattern().GetCells(_grid, Origin, 4));

            Assert.IsTrue(cells.Contains(new GridPosition(4, 6)), "Engelleyen nesnenin hücresi vurulur.");
            Assert.IsFalse(cells.Contains(new GridPosition(4, 7)), "Ardındaki hücreye geçmez.");
        }

        [Test]
        public void Cross_NonBlockingOccupant_DoesNotStop()
        {
            _grid.Register(new FakeOccupant { BlocksExplosion = false }, new GridPosition(4, 5));
            Assert.IsTrue(Positions(new CrossPattern().GetCells(_grid, Origin, 3)).Contains(new GridPosition(4, 7)));
        }

        [Test]
        public void Cross_ClampsAtGridEdge()
        {
            var cells = new CrossPattern().GetCells(_grid, new GridPosition(0, 0), 3);
            Assert.IsTrue(cells.All(c => _grid.InBounds(c.Position)));
            Assert.AreEqual(1 + 3 + 3, cells.Count);
        }

        [Test]
        public void Piercing_PassesThroughUpToPierceCount_ButNotWalls()
        {
            _grid.Register(new FakeOccupant { BlocksExplosion = true }, new GridPosition(5, 4));
            _grid.Register(new FakeOccupant { BlocksExplosion = true }, new GridPosition(6, 4));
            _grid.Register(new FakeOccupant { BlocksExplosion = true }, new GridPosition(7, 4));

            var cells = Positions(new PiercingPattern(2).GetCells(_grid, Origin, 4));

            Assert.IsTrue(cells.Contains(new GridPosition(7, 4)), "İki engeli delip üçüncüyü vurur.");
            Assert.IsFalse(cells.Contains(new GridPosition(8, 4)), "Üçüncü engelde durur.");

            _grid.SetSolidTerrain(new GridPosition(4, 5), true);
            Assert.IsFalse(Positions(new PiercingPattern(5).GetCells(_grid, Origin, 4)).Contains(new GridPosition(4, 5)));
        }
    }

    /// <summary>Zincirleme davranışı için sahte bomba: vurulunca grid'den çıkar ve kendi patlamasını kuyruğa ekler.</summary>
    internal sealed class FakeBomb : IGridOccupant, IExplodable
    {
        private readonly GridModel _grid;
        private readonly ExplosionProcessor _processor;

        public GridPosition Position { get; }
        public int DetonationCount { get; private set; }
        public bool BlocksExplosion => true;
        public bool BlocksMovementFor(IGridOccupant mover) => true;

        public FakeBomb(GridModel grid, ExplosionProcessor processor, GridPosition position)
        {
            _grid = grid;
            _processor = processor;
            Position = position;
            grid.Register(this, position);
        }

        public void Detonate()
        {
            if (DetonationCount > 0) return;
            DetonationCount++;
            _grid.Unregister(this, Position);
            _processor.Enqueue(new ExplosionRequest(Position, 2, new CrossPattern(), new DamageEffect(1, ExplosionVisual.Fire), this));
            _processor.Flush();
        }

        public void OnExplosionHit(ExplosionContext context) => Detonate();
    }

    public class ExplosionProcessorTests
    {
        private GridModel _grid;
        private ExplosionProcessor _processor;
        private int _explosions;

        [SetUp]
        public void SetUp()
        {
            _grid = new GridModel(11, 5);
            _processor = new ExplosionProcessor(_grid);
            _explosions = 0;
            _processor.Exploded += (_, _) => _explosions++;
        }

        [Test]
        public void ChainReaction_DetonatesBombsInRange_EachExactlyOnce()
        {
            var a = new FakeBomb(_grid, _processor, new GridPosition(1, 2));
            var b = new FakeBomb(_grid, _processor, new GridPosition(3, 2)); // a'nın menzilinde
            var c = new FakeBomb(_grid, _processor, new GridPosition(5, 2)); // b'nin menzilinde
            var far = new FakeBomb(_grid, _processor, new GridPosition(9, 2)); // kimsenin menzilinde değil

            a.Detonate();

            Assert.AreEqual(1, a.DetonationCount);
            Assert.AreEqual(1, b.DetonationCount);
            Assert.AreEqual(1, c.DetonationCount);
            Assert.AreEqual(0, far.DetonationCount);
            Assert.AreEqual(3, _explosions);
            Assert.AreEqual(0, _processor.Pending);
        }

        [Test]
        public void MutuallyReachableBombs_DoNotLoopForever()
        {
            var a = new FakeBomb(_grid, _processor, new GridPosition(2, 2));
            var b = new FakeBomb(_grid, _processor, new GridPosition(3, 2));

            a.Detonate();

            Assert.AreEqual(1, a.DetonationCount);
            Assert.AreEqual(1, b.DetonationCount);
            Assert.AreEqual(2, _explosions);
        }

        [Test]
        public void SourceIsNotHitByItsOwnExplosion()
        {
            var lone = new FakeOccupantExplodable();
            _grid.Register(lone, new GridPosition(5, 2));
            _processor.Enqueue(new ExplosionRequest(new GridPosition(5, 2), 1, new CrossPattern(),
                new DamageEffect(1, ExplosionVisual.Fire), lone));
            _processor.Flush();

            Assert.AreEqual(0, lone.Hits);
        }

        private sealed class FakeOccupantExplodable : IGridOccupant, IExplodable
        {
            public int Hits;
            public GridPosition Position => default;
            public bool BlocksExplosion => true;
            public bool BlocksMovementFor(IGridOccupant mover) => true;
            public void OnExplosionHit(ExplosionContext context) => Hits++;
        }
    }

    public class ExplosionEffectTests
    {
        private sealed class FakeCreature : IGridOccupant, IDamageable, IFreezable
        {
            public int DamageTaken;
            public float FrozenFor;
            public GridPosition Position => default;
            public bool BlocksExplosion => false;
            public bool BlocksMovementFor(IGridOccupant mover) => false;
            public bool IsAlive => true;
            public bool IsFrozen => FrozenFor > 0f;
            public void TakeDamage(DamageInfo damage) => DamageTaken += damage.Amount;
            public void Freeze(float duration) => FrozenFor = duration;
        }

        [Test]
        public void DamageEffect_DamagesButDoesNotFreeze()
        {
            var c = new FakeCreature();
            new DamageEffect(1, ExplosionVisual.Fire).ApplyTo(c, default, null);
            Assert.AreEqual(1, c.DamageTaken);
            Assert.IsFalse(c.IsFrozen);
        }

        [Test]
        public void FreezeEffect_FreezesButDoesNotDamage_AndIsIce()
        {
            var c = new FakeCreature();
            var effect = new FreezeEffect(3f);
            effect.ApplyTo(c, default, null);

            Assert.AreEqual(0, c.DamageTaken);
            Assert.AreEqual(3f, c.FrozenFor);
            Assert.AreEqual(ExplosionVisual.Ice, effect.Visual);
        }

        [Test]
        public void Effects_IgnoreObjectsWithoutMatchingInterface()
        {
            Assert.DoesNotThrow(() => new DamageEffect(1, ExplosionVisual.Fire).ApplyTo(new FakeOccupant(), default, null));
            Assert.DoesNotThrow(() => new FreezeEffect(1f).ApplyTo(new FakeOccupant(), default, null));
        }
    }
}
