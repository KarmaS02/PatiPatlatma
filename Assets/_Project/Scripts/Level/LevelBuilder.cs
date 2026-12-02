using System;
using System.Collections.Generic;
using PatiPatlatma.Bombs;
using PatiPatlatma.Data;
using PatiPatlatma.Entities.Enemies;
using PatiPatlatma.Entities.Enemies.AI;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using PatiPatlatma.MapObjects;
using PatiPatlatma.PowerUps;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace PatiPatlatma.Level
{
    /// <summary>
    /// <see cref="LevelData"/> + <see cref="LevelTheme"/> → çalışan sahne (Builder). Sıra önemlidir:
    /// önce grid (diğer her şey ona kaydolur), sonra servisler, en son varlıklar. Her katman pasif kurulur,
    /// ayarlanır ve sonra etkinleştirilir; böylece hiçbir Awake/OnEnable yarım ayarlanmış nesne görmez.
    /// Spawn metotları açıktır: testler ve ileride düşman fabrikası aynı yolu kullanır.
    /// </summary>
    public sealed class LevelBuilder
    {
        private const int FloorSortingOrder = -10;
        private const int WallSortingOrder = -5;

        private readonly LevelData _data;
        private readonly LevelTheme _theme;
        private readonly Transform _root;
        private Transform _entities;
        private AIService _ai;
        private EnemyFactory _enemyFactory;

        public LevelLayout Layout { get; private set; }
        public GridManager Grid { get; private set; }
        public Player Player { get; private set; }
        public List<DestructibleBlock> Boxes { get; } = new();
        public List<ExplosiveBarrel> Barrels { get; } = new();
        public List<PortalTile> Portals { get; } = new();
        public List<Enemy> Enemies { get; } = new();

        public LevelBuilder(LevelData data, Transform root)
        {
            _data = data ? data : throw new ArgumentNullException(nameof(data));
            _theme = data.Theme ? data.Theme : throw new ArgumentException($"{data.name}: LevelTheme atanmamış.");
            _root = root;
        }

        public void Build()
        {
            Layout = _data.ParseLayout();
            Grid = BuildGrid();
            BuildSystems();
            BuildEntities();
        }

        // ---------- Katmanlar ----------

        private GridManager BuildGrid()
        {
            var go = CreateInactive("Grid", _root);
            go.AddComponent<UnityEngine.Grid>().cellSize = Vector3.one;
            var floor = CreateTilemap(go.transform, "Floor", FloorSortingOrder);
            var walls = CreateTilemap(go.transform, "Walls", WallSortingOrder);

            for (int y = 0; y < Layout.Height; y++)
            for (int x = 0; x < Layout.Width; x++)
            {
                var p = new GridPosition(x, y);
                var kind = Layout[p];
                if (kind == CellKind.Border) walls.SetTile(p.ToVector3Int(), _theme.BorderTile);
                else if (kind == CellKind.Bookshelf) walls.SetTile(p.ToVector3Int(), _theme.BookshelfTile);
                else floor.SetTile(p.ToVector3Int(), _theme.FloorTile);
            }

            var manager = go.AddComponent<GridManager>();
            manager.Configure(Layout.Width, Layout.Height, walls);
            go.SetActive(true); // Awake: model kurulur, duvarlar okunur, servis kaydı
            return manager;
        }

        private void BuildSystems()
        {
            var go = CreateInactive("Systems", _root);
            go.AddComponent<ExplosionService>().Configure(_theme.Flames);
            go.AddComponent<BombFactory>();
            go.AddComponent<PowerUpFactory>().Configure(_theme.PowerUp);
            _ai = go.AddComponent<AIService>();
            _enemyFactory = go.AddComponent<EnemyFactory>();
            go.SetActive(true);
        }

        private void BuildEntities()
        {
            var root = CreateInactive("Entities", _root);
            _entities = root.transform;

            foreach (var cell in Layout.CellsOf(CellKind.Box)) SpawnBox(cell);
            foreach (var cell in Layout.RandomBoxCells(_data.DestructibleDensity, _data.RandomSeed, _data.SafeRadius)) SpawnBox(cell);
            foreach (var cell in Layout.CellsOf(CellKind.Barrel)) SpawnBarrel(cell);
            foreach (var cell in Layout.CellsOf(CellKind.Furniture)) SpawnFurniture(cell);
            for (int i = 0; i < Layout.PortalPairs.Count; i++)
                SpawnPortalPair(Layout.PortalPairs[i].A, Layout.PortalPairs[i].B, i);

            Player = Spawn(_theme.Player, Layout.PlayerSpawn);
            if (_data.AllowedBombTypes is { Length: > 0 }) Player.SetBombTypes(_data.AllowedBombTypes);

            // Düşmanlar pasif kökün altında yapılandırılır; kök açılınca hepsi birlikte uyanır.
            foreach (var (index, cell) in Layout.EnemySpawns)
            {
                if (index >= _data.EnemyRoster.Length || _data.EnemyRoster[index] == null)
                    throw new InvalidOperationException($"{_data.name}: haritadaki '{index + 1}' için düşman listesinde öğe yok.");
                SpawnEnemy(_data.EnemyRoster[index], cell);
            }

            root.SetActive(true);
            _ai.SetTarget(Player);
        }

        // ---------- Spawn API ----------

        public DestructibleBlock SpawnBox(GridPosition cell)
        {
            var box = Spawn(_theme.Box, cell);
            box.Configure(_data.LootTable);
            Boxes.Add(box);
            return box;
        }

        public ExplosiveBarrel SpawnBarrel(GridPosition cell)
        {
            var barrel = Spawn(_theme.Barrel, cell);
            barrel.Configure(_data.BarrelRange);
            Barrels.Add(barrel);
            return barrel;
        }

        public IndestructibleWall SpawnFurniture(GridPosition cell) => Spawn(_theme.Furniture, cell);

        public Enemy SpawnEnemy(EnemyData data, GridPosition cell)
        {
            var enemy = _enemyFactory.Spawn(data, cell, _entities);
            Enemies.Add(enemy);
            return enemy;
        }

        public (PortalTile A, PortalTile B) SpawnPortalPair(GridPosition a, GridPosition b, int colorIndex)
        {
            var first = Spawn(_theme.Portal, a);
            var second = Spawn(_theme.Portal, b);
            PortalTile.Link(first, second);

            var sprite = _theme.PortalSprite(colorIndex);
            if (sprite != null)
            {
                first.GetComponent<SpriteRenderer>().sprite = sprite;
                second.GetComponent<SpriteRenderer>().sprite = sprite;
            }

            Portals.Add(first);
            Portals.Add(second);
            return (first, second);
        }

        private T Spawn<T>(T prefab, GridPosition cell) where T : Component
        {
            if (prefab == null) throw new InvalidOperationException($"{_theme.name}: {typeof(T).Name} prefab atanmamış.");
            var world = Grid.CellToWorld(cell);
            var instance = Object.Instantiate(prefab, world, Quaternion.identity, _entities);
            instance.name = $"{prefab.name} {cell}";
            return instance;
        }

        // ---------- Yardımcılar ----------

        private static GameObject CreateInactive(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tilemap = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = sortingOrder;
            return tilemap;
        }
    }
}
