using System.Linq;
using PatiPatlatma.Data;
using PatiPatlatma.Editor.AssetGeneration;
using PatiPatlatma.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PatiPatlatma.Editor.LevelTools
{
    /// <summary>
    /// Bölüm sahnelerini kurar. Sahnede yalnızca kamera, ışık, post-process ve <see cref="LevelLoader"/> bulunur;
    /// harita, servisler ve varlıklar oyun başlarken LevelData'dan kurulur (sahne dosyası haritayı tutmaz).
    /// </summary>
    public static class LevelSceneBuilder
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string BootScenePath = ScenesFolder + "/Boot.unity";

        [MenuItem("Tools/Cat Bomber/Build Level Scenes", priority = 40)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build(LevelAssetGenerator.TestLevelId);
            Build(LevelAssetGenerator.FirstLevelId);
        }

        public static string Build(string levelId)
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

            string path = $"{ScenesFolder}/{levelId}.unity";
            EditorSceneManager.SaveScene(scene, path);
            AddToBuildSettings(path);
            Debug.Log($"[LevelTools] {path} kuruldu ({level.DisplayName}).");
            return path;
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
