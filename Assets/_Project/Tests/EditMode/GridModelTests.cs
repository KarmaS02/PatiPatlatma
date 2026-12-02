using System;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Tests.EditMode
{
    /// <summary>Test için sahte işgalci: engelleyip engellemediği ayarlanabilir.</summary>
    internal sealed class FakeOccupant : IGridOccupant
    {
        public GridPosition Position { get; set; }
        public bool Blocks { get; set; }
        public IGridOccupant IgnoredMover { get; set; }
        public bool BlocksExplosion { get; set; }

        public bool BlocksMovementFor(IGridOccupant mover) => Blocks && !ReferenceEquals(mover, IgnoredMover);
    }

    public class GridModelTests
    {
        private GridModel _grid;

        [SetUp] public void SetUp() => _grid = new GridModel(5, 4);

        [Test]
        public void Constructor_CreatesCellsWithMatchingPositions()
        {
            Assert.AreEqual(20, _grid.AllCells().Count());
            Assert.AreEqual(new GridPosition(3, 2), _grid.GetCell(new GridPosition(3, 2)).Position);
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(5, 0)]
        [TestCase(0, 4)]
        public void OutOfBounds_IsNotWalkable(int x, int y)
        {
            var p = new GridPosition(x, y);
            Assert.IsFalse(_grid.InBounds(p));
            Assert.IsFalse(_grid.IsWalkable(p, new FakeOccupant()));
            Assert.Throws<ArgumentOutOfRangeException>(() => _grid.GetCell(p));
        }

        [Test]
        public void SolidTerrain_BlocksMovement()
        {
            var p = new GridPosition(2, 2);
            _grid.SetSolidTerrain(p, true);
            Assert.IsFalse(_grid.IsWalkable(p, new FakeOccupant()));
        }

        [Test]
        public void BlockingOccupant_BlocksOthers_ButNotIgnoredMover()
        {
            var owner = new FakeOccupant();
            var stranger = new FakeOccupant();
            var bomb = new FakeOccupant { Blocks = true, IgnoredMover = owner };
            var p = new GridPosition(1, 1);
            _grid.Register(bomb, p);

            Assert.IsFalse(_grid.IsWalkable(p, stranger));
            Assert.IsTrue(_grid.IsWalkable(p, owner), "Bombayı bırakan, bombanın üstünden çıkabilmeli.");
        }

        [Test]
        public void NonBlockingOccupant_DoesNotBlock()
        {
            var p = new GridPosition(1, 1);
            _grid.Register(new FakeOccupant { Blocks = false }, p);
            Assert.IsTrue(_grid.IsWalkable(p, new FakeOccupant()));
        }

        [Test]
        public void Reservation_PreventsSecondMoverFromEnteringSameCell()
        {
            var a = new FakeOccupant();
            var b = new FakeOccupant();
            var target = new GridPosition(2, 1);

            Assert.IsTrue(_grid.TryReserve(target, a));
            Assert.IsFalse(_grid.TryReserve(target, b));
            Assert.IsTrue(_grid.IsWalkable(target, a), "Rezerve eden için hücre yürünebilir kalmalı.");

            _grid.ReleaseReservation(target, a);
            Assert.IsTrue(_grid.TryReserve(target, b));
        }

        [Test]
        public void Move_TransfersOccupant_ClearsReservation_AndRaisesEvent()
        {
            var mover = new FakeOccupant();
            var from = new GridPosition(0, 0);
            var to = new GridPosition(1, 0);
            _grid.Register(mover, from);
            _grid.TryReserve(to, mover);

            GridPosition? reportedTo = null;
            _grid.OccupantMoved += (_, _, t) => reportedTo = t;

            _grid.Move(mover, from, to);

            Assert.IsFalse(_grid.GetCell(from).Contains(mover));
            Assert.IsTrue(_grid.GetCell(to).Contains(mover));
            Assert.IsNull(_grid.GetCell(to).ReservedBy);
            Assert.AreEqual(to, reportedTo);
        }

        [Test]
        public void Move_FromWrongCell_Throws()
        {
            var mover = new FakeOccupant();
            _grid.Register(mover, new GridPosition(0, 0));
            Assert.Throws<InvalidOperationException>(() => _grid.Move(mover, new GridPosition(3, 3), new GridPosition(3, 2)));
        }

        [Test]
        public void Unregister_RemovesOccupantAndItsReservation()
        {
            var mover = new FakeOccupant();
            var p = new GridPosition(2, 2);
            _grid.Register(mover, p);
            _grid.TryReserve(p, mover);

            _grid.Unregister(mover, p);

            Assert.IsFalse(_grid.GetCell(p).Contains(mover));
            Assert.IsNull(_grid.GetCell(p).ReservedBy);
        }

        [Test]
        public void GetOccupants_FiltersByType()
        {
            var p = new GridPosition(1, 2);
            _grid.Register(new FakeOccupant(), p);
            _grid.Register(new FakeOccupant(), p);

            Assert.AreEqual(2, _grid.GetOccupants<FakeOccupant>(p).Count());
            Assert.AreEqual(0, _grid.GetOccupants<string>(p).Count());
        }
    }

    public class GridPositionTests
    {
        [Test]
        public void Step_UsesDirectionOffsets()
        {
            var p = new GridPosition(3, 3);
            Assert.AreEqual(new GridPosition(3, 4), p.Step(Direction.Up));
            Assert.AreEqual(new GridPosition(3, 2), p.Step(Direction.Down));
            Assert.AreEqual(new GridPosition(2, 3), p.Step(Direction.Left));
            Assert.AreEqual(new GridPosition(4, 3), p.Step(Direction.Right));
            Assert.AreEqual(p, p.Step(Direction.None));
        }

        [Test]
        public void Opposite_IsSymmetric()
        {
            foreach (var d in DirectionExtensions.Cardinals)
                Assert.AreEqual(d, d.Opposite().Opposite());
        }

        [Test]
        public void Distance_IsManhattan()
        {
            Assert.AreEqual(5, new GridPosition(0, 0).DistanceTo(new GridPosition(2, -3)));
        }

        [TestCase(1f, 0.2f, Direction.Right)]
        [TestCase(-0.2f, -1f, Direction.Down)]
        [TestCase(0.1f, 0.1f, Direction.None)]
        public void FromVector_PicksDominantAxis(float x, float y, Direction expected)
        {
            Assert.AreEqual(expected, DirectionExtensions.FromVector(new UnityEngine.Vector2(x, y)));
        }
    }
}
