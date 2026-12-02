using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Entities.Enemies.AI;
using PatiPatlatma.Entities.Enemies.AI.Strategies;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;

namespace PatiPatlatma.Tests.EditMode
{
    internal sealed class FakeAgent : IAIAgent
    {
        public GridPosition Position { get; set; }
        public Direction Facing { get; set; } = Direction.Down;
        public bool BlocksExplosion => false;
        public bool BlocksMovementFor(IGridOccupant mover) => false;
    }

    public class PathfindingTests
    {
        private GridModel _grid;
        private FakeAgent _agent;

        [SetUp]
        public void SetUp()
        {
            _grid = new GridModel(7, 5);
            _agent = new FakeAgent();
        }

        [Test]
        public void OpenField_FindsShortestPath()
        {
            var path = Pathfinding.FindPath(_grid, new GridPosition(0, 0), new GridPosition(3, 2), _agent);
            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(new GridPosition(3, 2), path.Last());
        }

        [Test]
        public void StartIsGoal_GivesEmptyPath()
        {
            Assert.AreEqual(0, Pathfinding.FindPath(_grid, new GridPosition(1, 1), new GridPosition(1, 1), _agent).Count);
            Assert.AreEqual(Direction.None, Pathfinding.FirstStep(new GridPosition(1, 1), new List<GridPosition>()));
        }

        [Test]
        public void GoesAroundWalls()
        {
            for (int y = 0; y < 4; y++) _grid.SetSolidTerrain(new GridPosition(2, y), true); // (2,4) açık

            var path = Pathfinding.FindPath(_grid, new GridPosition(0, 0), new GridPosition(4, 0), _agent);

            Assert.IsNotNull(path);
            Assert.Contains(new GridPosition(2, 4), path, "Duvarın tek açıklığından geçmeli.");
            Assert.AreEqual(12, path.Count, "En kısa dolambaç: 6 yukarı-sağ + 6 sağ-aşağı.");
        }

        [Test]
        public void Unreachable_ReturnsNull()
        {
            for (int y = 0; y < 5; y++) _grid.SetSolidTerrain(new GridPosition(3, y), true);
            Assert.IsNull(Pathfinding.FindPath(_grid, new GridPosition(0, 0), new GridPosition(6, 0), _agent));
        }

        [Test]
        public void BlockingOccupants_AndAvoidedCells_AreNotEntered()
        {
            _grid.Register(new FakeOccupant { Blocks = true }, new GridPosition(1, 0));
            var path = Pathfinding.FindPath(_grid, new GridPosition(0, 0), new GridPosition(2, 0), _agent,
                avoid: p => p == new GridPosition(1, 1));

            Assert.IsNotNull(path);
            Assert.IsFalse(path.Contains(new GridPosition(1, 0)));
            Assert.IsFalse(path.Contains(new GridPosition(1, 1)));
            Assert.AreEqual(6, path.Count, "Engel ve kaçınılan hücre yüzünden iki sıra yukarıdan dolanır.");
        }

        [Test]
        public void MaxDepth_LimitsSearch()
        {
            Assert.IsNull(Pathfinding.FindPath(_grid, new GridPosition(0, 0), new GridPosition(6, 4), _agent, maxDepth: 5));
            Assert.IsNotNull(Pathfinding.FindPath(_grid, new GridPosition(0, 0), new GridPosition(6, 4), _agent, maxDepth: 10));
        }

        [Test]
        public void FindNearest_ReturnsClosestMatchingCell()
        {
            var path = Pathfinding.FindNearest(_grid, new GridPosition(3, 2), _agent, p => p.X == 0 || p.X == 6);
            Assert.AreEqual(3, path.Count);
        }
    }

    public class StrategyTests
    {
        private GridModel _grid;
        private FakeAgent _agent;
        private HashSet<GridPosition> _burning;
        private HashSet<GridPosition> _threat;
        private AIContext _context;

        [SetUp]
        public void SetUp()
        {
            _grid = new GridModel(7, 5);
            _agent = new FakeAgent { Position = new GridPosition(3, 2) };
            _burning = new HashSet<GridPosition>();
            _threat = new HashSet<GridPosition>();
            _context = new AIContext(_grid, new System.Random(1), map =>
            {
                map.AddBurning(_burning);
                map.AddThreat(_threat);
            });
        }

        private sealed class FixedStrategy : IMovementStrategy
        {
            public Direction NextMove(IAIAgent self, AIContext context) => Direction.Left;
        }

        [Test]
        public void Wander_NeverStepsIntoWallsOrFlames()
        {
            _grid.SetSolidTerrain(new GridPosition(3, 3), true);
            _grid.SetSolidTerrain(new GridPosition(2, 2), true);
            _burning.Add(new GridPosition(4, 2));
            _context.InvalidateDanger();
            var wander = new RandomWanderStrategy(turnChance: 1f);

            for (int i = 0; i < 50; i++)
                Assert.AreEqual(Direction.Down, wander.NextMove(_agent, _context), "Tek güvenli çıkış aşağı.");
        }

        [Test]
        public void Wander_KeepsGoingForward_WhenTurnChanceIsZero()
        {
            _agent.Facing = Direction.Right;
            var wander = new RandomWanderStrategy(turnChance: 0f);
            for (int i = 0; i < 20; i++) Assert.AreEqual(Direction.Right, wander.NextMove(_agent, _context));
        }

        [Test]
        public void Wander_DoesNotReverse_UnlessDeadEnd()
        {
            _agent.Facing = Direction.Right;
            _grid.SetSolidTerrain(new GridPosition(4, 2), true); // önü kapalı
            var wander = new RandomWanderStrategy(turnChance: 1f);

            for (int i = 0; i < 50; i++) Assert.AreNotEqual(Direction.Left, wander.NextMove(_agent, _context));

            _grid.SetSolidTerrain(new GridPosition(3, 3), true);
            _grid.SetSolidTerrain(new GridPosition(3, 1), true); // çıkmaz sokak
            Assert.AreEqual(Direction.Left, wander.NextMove(_agent, _context));
        }

        [Test]
        public void Wander_Boxed_ReturnsNone()
        {
            foreach (var d in DirectionExtensions.Cardinals) _grid.SetSolidTerrain(_agent.Position.Step(d), true);
            Assert.AreEqual(Direction.None, new RandomWanderStrategy().NextMove(_agent, _context));
        }

        [Test]
        public void Chase_FollowsShortestPath_AroundWall()
        {
            _agent.Position = new GridPosition(0, 0);
            _grid.SetSolidTerrain(new GridPosition(1, 0), true);
            _context.Target = new FakeOccupant { Position = new GridPosition(2, 0) };
            var chase = new ChaseStrategy(6, new FixedStrategy());

            Assert.IsTrue(chase.IsTracking(_agent, _context));
            Assert.AreEqual(Direction.Up, chase.NextMove(_agent, _context));
        }

        [Test]
        public void Chase_OutOfRangeOrNoTarget_FallsBack()
        {
            var chase = new ChaseStrategy(2, new FixedStrategy());
            Assert.IsFalse(chase.IsTracking(_agent, _context));
            Assert.AreEqual(Direction.Left, chase.NextMove(_agent, _context));

            _context.Target = new FakeOccupant { Position = new GridPosition(6, 4) };
            Assert.IsFalse(chase.IsTracking(_agent, _context));
            Assert.AreEqual(Direction.Left, chase.NextMove(_agent, _context));
        }

        [Test]
        public void Bomber_InDanger_FleesToSafety()
        {
            for (int x = 0; x < 7; x++) _threat.Add(new GridPosition(x, 2));
            _threat.Add(new GridPosition(3, 3));
            _context.InvalidateDanger();

            var dir = new BomberStrategy(7, 2).NextMove(_agent, _context);
            Assert.AreEqual(Direction.Down, dir, "Tek adımda güvene çıkan yön (3,1).");
        }

        [Test]
        public void Bomber_NeverWalksIntoThreatenedCells()
        {
            _agent.Position = new GridPosition(0, 0);
            _context.Target = new FakeOccupant { Position = new GridPosition(4, 0) };
            _threat.Add(new GridPosition(1, 0));
            _context.InvalidateDanger();

            Assert.AreEqual(Direction.Up, new BomberStrategy(7, 2).NextMove(_agent, _context));
        }

        [Test]
        public void Bomber_PlacesBomb_OnlyWhenItHitsTheTarget_AndCanEscape()
        {
            var corridor = new GridModel(5, 1);
            var ctx = new AIContext(corridor, new System.Random(1));
            var self = new FakeAgent { Position = new GridPosition(0, 0) };
            var bomber = new BomberStrategy(7, 2);

            ctx.Target = new FakeOccupant { Position = new GridPosition(4, 0) };
            Assert.IsFalse(bomber.ShouldPlaceBomb(self, ctx), "Menzilde vurulacak bir şey yok.");

            ctx.Target = new FakeOccupant { Position = new GridPosition(2, 0) };
            Assert.IsTrue(bomber.ShouldPlaceBomb(self, ctx), "Hedef menzilde ve (3,0)'a kaçılabilir.");

            var deadEnd = new AIContext(new GridModel(3, 1), new System.Random(1))
            {
                Target = new FakeOccupant { Position = new GridPosition(2, 0) },
            };
            Assert.IsFalse(bomber.ShouldPlaceBomb(self, deadEnd), "Kaçış yoksa intihar etmez.");
        }

        [Test]
        public void Context_RebuildsDangerLazily()
        {
            int builds = 0;
            var ctx = new AIContext(_grid, new System.Random(1), _ => builds++);

            _ = ctx.Danger;
            _ = ctx.Danger;
            Assert.AreEqual(1, builds);

            ctx.InvalidateDanger();
            _ = ctx.Danger;
            Assert.AreEqual(2, builds);
        }
    }
}
