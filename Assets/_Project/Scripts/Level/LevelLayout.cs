using System;
using System.Collections.Generic;
using System.Linq;
using PatiPatlatma.Grid;

namespace PatiPatlatma.Level
{
    public enum CellKind
    {
        Floor,        // '.' rastgele kutu konabilir
        ClearFloor,   // '_' hep boş kalır
        Border,       // 'W' dış duvar karosu
        Bookshelf,    // '#' iç duvar karosu
        Box,          // 'x' sabit karton kutu
        Barrel,       // 'o' süt kutusu
        Furniture,    // 'F' kırılmaz koltuk (varlık)
        Portal,       // 'a'..'h' eşli kedi kapıları
        PlayerSpawn,  // 'P'
        EnemySpawn,   // '1'..'9' → LevelData düşman listesinin n. öğesi
    }

    /// <summary>
    /// Metin haritanın ayrıştırılmış hali (saf C#, Unity'den bağımsız; EditMode'da test edilir).
    /// Metnin ilk satırı haritanın ÜST satırıdır; grid'de y yukarı doğru artar.
    /// </summary>
    public sealed class LevelLayout
    {
        public const string Legend = "W dış duvar, # kitaplık, . zemin (rastgele kutu olabilir), _ boş zemin, x kutu, o süt kutusu, F koltuk, P oyuncu, a-h kapı çiftleri, 1-9 düşman (LevelData listesindeki sıra)";

        private readonly CellKind[,] _cells;
        private readonly List<(GridPosition A, GridPosition B)> _portalPairs;
        private readonly List<(int RosterIndex, GridPosition Cell)> _enemySpawns;

        public int Width { get; }
        public int Height { get; }
        public GridPosition PlayerSpawn { get; }
        public IReadOnlyList<(GridPosition A, GridPosition B)> PortalPairs => _portalPairs;

        /// <summary>Düşman doğma noktaları; RosterIndex 0 tabanlıdır ('1' → 0).</summary>
        public IReadOnlyList<(int RosterIndex, GridPosition Cell)> EnemySpawns => _enemySpawns;

        private LevelLayout(CellKind[,] cells, GridPosition spawn, List<(GridPosition, GridPosition)> portals,
            List<(int, GridPosition)> enemies)
        {
            _cells = cells;
            Width = cells.GetLength(0);
            Height = cells.GetLength(1);
            PlayerSpawn = spawn;
            _portalPairs = portals;
            _enemySpawns = enemies;
        }

        public CellKind this[GridPosition p] => _cells[p.X, p.Y];

        public IEnumerable<GridPosition> CellsOf(CellKind kind)
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (_cells[x, y] == kind) yield return new GridPosition(x, y);
        }

        /// <summary>Duvar karosu mu? (Tilemap'e yazılır, grid'de statik engel olur.)</summary>
        public static bool IsTerrainWall(CellKind kind) => kind is CellKind.Border or CellKind.Bookshelf;

        /// <summary>
        /// '.' hücrelerine yoğunluk oranında rastgele kutu dağıtır. Oyuncunun doğduğu yere
        /// <paramref name="safeRadius"/> (Manhattan) içinde kutu konmaz ki ilk bomba için kaçış yolu olsun.
        /// Aynı tohum her zaman aynı haritayı verir.
        /// </summary>
        public IReadOnlyList<GridPosition> RandomBoxCells(float density, int seed, int safeRadius)
        {
            var rng = new Random(seed);
            var result = new List<GridPosition>();
            foreach (var cell in CellsOf(CellKind.Floor))
            {
                bool roll = rng.NextDouble() < density; // her hücre için zar atılır: düzen tohuma göre sabit
                if (roll && cell.DistanceTo(PlayerSpawn) > safeRadius) result.Add(cell);
            }

            return result;
        }

        public static LevelLayout Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new FormatException("Harita metni boş.");

            var rows = text.Replace("\r", "").Split('\n')
                .Select(r => r.TrimEnd())
                .Where(r => r.Length > 0)
                .ToList();

            int width = rows[0].Length;
            int height = rows.Count;
            for (int i = 0; i < rows.Count; i++)
                if (rows[i].Length != width)
                    throw new FormatException($"Satır {i + 1} genişliği {rows[i].Length}, beklenen {width}.");

            var cells = new CellKind[width, height];
            var portals = new Dictionary<char, List<GridPosition>>();
            GridPosition? spawn = null;
            var enemies = new List<(int, GridPosition)>();

            for (int row = 0; row < height; row++)
            for (int x = 0; x < width; x++)
            {
                char c = rows[row][x];
                var pos = new GridPosition(x, height - 1 - row);
                cells[x, pos.Y] = Classify(c, pos);

                if (c == 'P')
                {
                    if (spawn.HasValue) throw new FormatException($"Birden fazla oyuncu doğma noktası: {spawn.Value} ve {pos}.");
                    spawn = pos;
                }
                else if (c is >= '1' and <= '9')
                {
                    enemies.Add((c - '1', pos));
                }
                else if (c is >= 'a' and <= 'h')
                {
                    if (!portals.TryGetValue(c, out var list)) portals[c] = list = new List<GridPosition>();
                    list.Add(pos);
                }
            }

            if (!spawn.HasValue) throw new FormatException("Haritada oyuncu doğma noktası (P) yok.");

            var pairs = new List<(GridPosition, GridPosition)>();
            foreach (var pair in portals.OrderBy(p => p.Key))
            {
                if (pair.Value.Count != 2)
                    throw new FormatException($"'{pair.Key}' kapısı {pair.Value.Count} kez geçiyor; tam 2 olmalı.");
                pairs.Add((pair.Value[0], pair.Value[1]));
            }

            return new LevelLayout(cells, spawn.Value, pairs, enemies);
        }

        private static CellKind Classify(char c, GridPosition pos) => c switch
        {
            '.' => CellKind.Floor,
            '_' => CellKind.ClearFloor,
            'W' => CellKind.Border,
            '#' => CellKind.Bookshelf,
            'x' => CellKind.Box,
            'o' => CellKind.Barrel,
            'F' => CellKind.Furniture,
            'P' => CellKind.PlayerSpawn,
            >= 'a' and <= 'h' => CellKind.Portal,
            >= '1' and <= '9' => CellKind.EnemySpawn,
            _ => throw new FormatException($"{pos} konumunda bilinmeyen karakter '{c}'. Gösterim: {Legend}"),
        };
    }
}
