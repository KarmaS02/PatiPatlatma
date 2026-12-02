using System.Collections.Generic;
using System.IO;
using System.Linq;
using PatiPatlatma.Bombs;
using PatiPatlatma.Data;
using PatiPatlatma.Editor.AssetGeneration;
using PatiPatlatma.Entities;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace PatiPatlatma.Editor.LevelTools
{
    /// <summary>
    /// Faz 1 test haritasını (15x13, kenar duvarları + klasik sütun düzeni) sıfırdan kurar.
    /// Faz 3'te LevelData/LevelBuilder ile değiştirilecek; o zamana kadar tekrar üretilebilir test sahnesi.
    /// </summary>
    public static class TestLevelBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Level_Test.unity";
        public const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string PlayerConfigPath = "Assets/_Project/ScriptableObjects/Config/PlayerConfig.asset";
        private const string InputActionsPath = "Assets/_Project/Input/GameControls.inputactions";

        private const int Width = 15;
        private const int Height = 13;
        public static readonly GridPosition PlayerSpawn = new(1, Height - 2);

        [MenuItem("Tools/Cat Bomber/Build Test Level", priority = 40)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var gridManager = BuildGrid();
            var center = new Vector3(Width / 2f, Height / 2f, 0f);
            SceneScaffolding.CreatePixelPerfectCamera(center);
            SceneScaffolding.CreateGlobalLight();
            SceneScaffolding.CreateGlobalVolume();
            BuildSystems();
            BuildPlayer(gridManager);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log($"[LevelTools] {ScenePath} kuruldu.");
        }

        private static GridManager BuildGrid()
        {
            var gridGo = new GameObject("Grid");
            var unityGrid = gridGo.AddComponent<UnityEngine.Grid>();
            unityGrid.cellSize = Vector3.one;

            var floor = CreateTilemap(gridGo.transform, "Floor", -10);
            var walls = CreateTilemap(gridGo.transform, "Walls", -5);

            var floorTile = AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.FloorRuleTilePath);
            var bookshelf = AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.BookshelfTilePath);
            var border = AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.BorderWallTilePath);
            if (floorTile == null || bookshelf == null || border == null)
                throw new FileNotFoundException("Karo asset'leri yok. Önce Tools ▸ Cat Bomber ▸ Generate All Assets çalıştırın.");

            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                bool isBorder = x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
                bool isPillar = !isBorder && x % 2 == 0 && y % 2 == 0;

                if (isBorder) walls.SetTile(cell, border);
                else if (isPillar) walls.SetTile(cell, bookshelf);
                else floor.SetTile(cell, floorTile);
            }

            var manager = gridGo.AddComponent<GridManager>();
            manager.Configure(Width, Height, walls);
            EditorUtility.SetDirty(manager);
            return manager;
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tilemap = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = sortingOrder;
            return tilemap;
        }

        private static void BuildPlayer(GridManager grid)
        {
            var go = new GameObject("Player");
            go.transform.position = new Vector3(PlayerSpawn.X + 0.5f, PlayerSpawn.Y + 0.5f, 0f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 10;

            var input = go.AddComponent<PlayerInputHandler>();
            input.SetActions(AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath));

            var player = go.AddComponent<Player>(); // GridMover RequireComponent ile eklenir
            player.SetConfig(LoadOrCreatePlayerConfig());
            player.SetBombTypes(GameplayAssetGenerator.LoadBombData());

            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Sprites/Characters/Cat.png")
                .OfType<Sprite>().ToDictionary(s => s.name);
            var animator = go.AddComponent<CharacterAnimator>();
            animator.Configure(player, Frames(sprites, "Down"), Frames(sprites, "Up"), Frames(sprites, "Side"), sprites["Cat_Down_Dead"]);
            renderer.sprite = sprites["Cat_Down_Idle"];

            EditorUtility.SetDirty(go);
        }

        /// <summary>Sahne servisleri: patlama ve bomba fabrikası (GridManager'dan sonra Awake olurlar).</summary>
        private static void BuildSystems()
        {
            var systems = new GameObject("Systems");
            systems.AddComponent<ExplosionService>()
                .Configure(AssetDatabase.LoadAssetAtPath<FlameSpriteLibrary>(GameplayAssetGenerator.FlameLibraryPath));
            systems.AddComponent<BombFactory>();
        }

        private static DirectionalFrames Frames(IReadOnlyDictionary<string, Sprite> sprites, string dir) => new()
        {
            idle = sprites[$"Cat_{dir}_Idle"],
            walk = new[] { sprites[$"Cat_{dir}_Walk1"], sprites[$"Cat_{dir}_Idle"], sprites[$"Cat_{dir}_Walk2"], sprites[$"Cat_{dir}_Idle"] },
        };

        private static PlayerConfig LoadOrCreatePlayerConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(PlayerConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<PlayerConfig>();
            AssetDatabase.CreateAsset(config, PlayerConfigPath);
            return config;
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != BootScenePath)) scenes.Insert(0, new EditorBuildSettingsScene(BootScenePath, true));
            if (scenes.All(s => s.path != path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
