using System.Linq;
using PatiPatlatma.Editor.AssetGeneration;
using PatiPatlatma.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PatiPatlatma.Editor.LevelTools
{
    /// <summary>
    /// Sahneleri kurar. Bölüm sahnelerinde yalnızca kamera, ışık, post-process ve <see cref="LevelLoader"/> bulunur;
    /// harita, servisler ve varlıklar oyun başlarken LevelData'dan kurulur. "Gameplay" menünün kullandığı ortak
    /// bölüm sahnesidir (hangi bölümün yükleneceğini GameManager söyler); Level_Test/Level_01 testler ve
    /// doğrudan deneme içindir. MainMenu sahnesi yalnızca dekor içerir — menü ekranı kalıcı UI'dadır.
    /// </summary>
    public static class LevelSceneBuilder
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string BootScenePath = ScenesFolder + "/Boot.unity";
        public static string MenuScenePath => $"{ScenesFolder}/{UIAssetGenerator.MenuSceneName}.unity";
        public static string GameplayScenePath => $"{ScenesFolder}/{UIAssetGenerator.GameplaySceneName}.unity";

        [MenuItem("Tools/Cat Bomber/Build Scenes", priority = 40)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildMenuScene();
            Build(LevelAssetGenerator.FirstLevelId, UIAssetGenerator.GameplaySceneName);
            Build(LevelAssetGenerator.TestLevelId);
            Build(LevelAssetGenerator.FirstLevelId);
            OrderBuildSettings();
        }

        public static string Build(string levelId, string sceneName = null)
        {
            var level = LevelAssetGenerator.LoadLevel(levelId);
            if (level == null)
                throw new System.IO.FileNotFoundException($"{levelId} LevelData yok. Önce Tools ▸ Cat Bomber ▸ Generate All Assets çalıştırın.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var layout = level.ParseLayout();

            SceneScaffolding.CreatePixelPerfectCamera(new Vector3(layout.Width / 2f, layout.Height / 2f, 0f));
            SceneScaffolding.CreateGlobalLight();
            SceneScaffolding.CreateGlobalVolume();

            var loader = new GameObject("Level").AddComponent<LevelLoader>();
            loader.SetLevel(level);
            EditorUtility.SetDirty(loader);

            string path = $"{ScenesFolder}/{sceneName ?? levelId}.unity";
            EditorSceneManager.SaveScene(scene, path);
            AddToBuildSettings(path);
            Debug.Log($"[LevelTools] {path} kuruldu ({level.DisplayName}).");
            return path;
        }

        /// <summary>Menü arka planı: halı zeminli, kenarı kitaplıklı bir oda (oynanmaz, yalnızca görüntü).</summary>
        public static string BuildMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            const int w = 32, h = 18;
            SceneScaffolding.CreatePixelPerfectCamera(new Vector3(w / 2f, h / 2f, 0f));
            SceneScaffolding.CreateGlobalLight();
            SceneScaffolding.CreateGlobalVolume();

            var grid = new GameObject("MenuBackdrop").AddComponent<UnityEngine.Grid>();
            var floor = Tilemap(grid.transform, "Floor", -10);
            var walls = Tilemap(grid.transform, "Walls", -5);
            var floorTile = AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.FloorRuleTilePath);
            var shelf = AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.BookshelfTilePath);
            var border = AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.BorderWallTilePath);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                if (edge) walls.SetTile(cell, border);
                else if (y == h - 2 && x % 3 != 0) walls.SetTile(cell, shelf);
                else floor.SetTile(cell, floorTile);
            }

            EditorSceneManager.SaveScene(scene, MenuScenePath);
            AddToBuildSettings(MenuScenePath);
            return MenuScenePath;
        }

        private static Tilemap Tilemap(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var map = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return map;
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Boot her zaman 0. sahne; ardından menü ve oyun sahnesi, en sonda test/deneme sahneleri.</summary>
        public static void OrderBuildSettings()
        {
            var first = new[] { BootScenePath, MenuScenePath, GameplayScenePath };
            var rest = EditorBuildSettings.scenes.Where(s => !first.Contains(s.path)).ToList();
            EditorBuildSettings.scenes = first.Select(p => new EditorBuildSettingsScene(p, true)).Concat(rest).ToArray();
        }
    }
}
