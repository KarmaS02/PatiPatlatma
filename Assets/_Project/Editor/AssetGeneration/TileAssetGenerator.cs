using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Üretilmiş sprite'lardan Tile / RuleTile asset'lerini ve "CatHouse" Tile Palette'ini oluşturur.
    /// Var olan asset'ler yerinde güncellenir, GUID'ler korunur (sahnelerdeki referanslar kopmaz).
    /// </summary>
    public static class TileAssetGenerator
    {
        public const string TilesRoot = "Assets/_Project/Tiles";
        public const string FloorRuleTilePath = TilesRoot + "/RuleTiles/FloorRuleTile.asset";
        public const string BookshelfTilePath = TilesRoot + "/Bookshelf.asset";
        public const string BorderWallTilePath = TilesRoot + "/BorderWall.asset";
        private const string PaletteFolder = TilesRoot + "/Palettes";
        private const string PaletteName = "CatHouse";

        public static void Generate()
        {
            Directory.CreateDirectory(TilesRoot + "/RuleTiles");
            Directory.CreateDirectory(PaletteFolder);

            var floor = CreateFloorRuleTile();
            var bookshelf = CreateTile(BookshelfTilePath, LoadSprite("Tiles/Bookshelf.png", "Bookshelf"));
            var border = CreateTile(BorderWallTilePath, LoadSprite("Tiles/BorderWall.png", "BorderWall"));

            CreatePalette(new TileBase[] { floor, bookshelf, border });
            AssetDatabase.SaveAssets();
            Debug.Log("[AssetGen] Karolar ve CatHouse paleti üretildi.");
        }

        /// <summary>
        /// Zemin RuleTile: üst komşusu da zeminse düz parke; değilse (üstünde duvar var) gölgeli varsayılan sprite.
        /// "NotThis" yerine "This + varsayılan" kullanılır (create-tile-palette-or-rule-tiles skill önerisi).
        /// </summary>
        private static RuleTile CreateFloorRuleTile()
        {
            var plain = LoadSprite("Tiles/Floor.png", "Floor_Plain");
            var shadow = LoadSprite("Tiles/Floor.png", "Floor_Shadow");

            var tile = LoadOrCreate<RuleTile>(FloorRuleTilePath);
            tile.m_DefaultSprite = shadow;
            tile.m_DefaultColliderType = Tile.ColliderType.None;

            var rule = new RuleTile.TilingRule
            {
                m_Sprites = new[] { plain },
                m_ColliderType = Tile.ColliderType.None,
                m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
                m_Neighbors = new List<int> { RuleTile.TilingRuleOutput.Neighbor.This },
                m_NeighborPositions = new List<Vector3Int> { Vector3Int.up },
            };
            tile.m_TilingRules = new List<RuleTile.TilingRule> { rule };

            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Tile CreateTile(string path, Sprite sprite)
        {
            var tile = LoadOrCreate<Tile>(path);
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None; // çarpışma grid mantığında, fizikte değil
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void CreatePalette(IReadOnlyList<TileBase> tiles)
        {
            string prefabPath = $"{PaletteFolder}/{PaletteName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                GridPaletteUtility.CreateNewPalette(PaletteFolder, PaletteName,
                    GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Automatic,
                    new Vector3(1f, 1f, 0f), GridLayout.CellSwizzle.XYZ);
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var tilemap = root.GetComponentInChildren<Tilemap>();
                tilemap.ClearAllTiles();
                for (int i = 0; i < tiles.Count; i++)
                    tilemap.SetTile(new Vector3Int(i, 0, 0), tiles[i]);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var hasGridPalette = AssetDatabase.LoadAllAssetsAtPath(prefabPath).OfType<GridPalette>().Any();
            if (!hasGridPalette) Debug.LogWarning($"{prefabPath}: GridPalette alt-asset'i bulunamadı.");
        }

        public static Sprite LoadSprite(string relativeToSprites, string spriteName)
        {
            string path = $"{SpriteSheetBuilder.SpritesRoot}/{relativeToSprites}";
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == spriteName);
            if (sprite == null) throw new FileNotFoundException($"{path} içinde '{spriteName}' sprite'ı yok. Önce sprite'ları üretin.");
            return sprite;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
