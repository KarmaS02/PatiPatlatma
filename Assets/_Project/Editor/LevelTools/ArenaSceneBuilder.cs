using PatiPatlatma.Arena;
using PatiPatlatma.Core;
using PatiPatlatma.Editor.AssetGeneration;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PatiPatlatma.Editor.LevelTools
{
    /// <summary>
    /// Oyunun iki sahnesini koddan kurar. Boot: kamera ve <see cref="GameBootstrap"/> (servisleri sıfırlar, Arena'yı açar).
    /// Arena: pixel-perfect kamera (oyun alanı solda, künyeler sağda), global 2D ışık ve yazı tipi atanmış
    /// <see cref="ArenaApp"/>. Geri kalan her şey (karolar, arayüz) çalışırken üretilir.
    /// </summary>
    public static class ArenaSceneBuilder
    {
        public const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        public const string ScenePath = "Assets/_Project/Scenes/Arena.unity";

        [MenuItem("Pati Arena/Sahneleri kur (Boot + Arena)")]
        public static void BuildAll()
        {
            BuildBoot();
            Build();
        }

        public static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneScaffolding.CreatePixelPerfectCamera(Vector3.zero);
            new GameObject("Bootstrap").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, BootPath);
            RegisterInBuild();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Oyun alanı x 0..15, y 0..-13; görüş 30x16.875 karo → kamera (14, -6.5): solda 1 karo boşluk, sağda panel.
            SceneScaffolding.CreatePixelPerfectCamera(new Vector3(14f, -6.5f, 0f));
            SceneScaffolding.CreateGlobalLight();

            var app = new GameObject("PatiArena").AddComponent<ArenaApp>();
            app.Configure(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontGenerator.FontPath));

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuild();
            Debug.Log("[Arena] Sahne kuruldu: " + ScenePath);
        }

        /// <summary>Derleme listesi: Boot ilk, Arena ikinci; oyunun başka sahnesi yok.</summary>
        public static void RegisterInBuild()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootPath, true),
                new EditorBuildSettingsScene(ScenePath, true),
            };
        }
    }
}
