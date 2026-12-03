using System.Linq;
using PatiPatlatma.Arena;
using PatiPatlatma.Editor.AssetGeneration;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PatiPatlatma.Editor.LevelTools
{
    /// <summary>
    /// Pati Arena sahnesini koddan kurar: pixel-perfect kamera (oyun alanı solda, künyeler sağda), global 2D ışık
    /// ve yazı tipi atanmış <see cref="ArenaApp"/>. Geri kalan her şey (karolar, arayüz) çalışırken üretilir.
    /// </summary>
    public static class ArenaSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Arena.unity";

        [MenuItem("Pati Patlatma/Sahneler/Arena sahnesini kur")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Oyun alanı x 0..15, y 0..-13; görüş 30x16.875 karo → kamera (14, -6.5): solda 1 karo boşluk, sağda panel.
            var cam = SceneScaffolding.CreatePixelPerfectCamera(new Vector3(14f, -6.5f, 0f));
            cam.backgroundColor = new Color32(0xf4, 0xe7, 0xcf, 0xff);
            cam.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            SceneScaffolding.CreateGlobalLight();

            var app = new GameObject("PatiArena").AddComponent<ArenaApp>();
            app.Configure(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontGenerator.FontPath));

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuild();
            Debug.Log("[Arena] Sahne kuruldu: " + ScenePath);
        }

        /// <summary>Derleme listesi: Boot ilk, Arena ikinci; diğerleri olduğu gibi.</summary>
        public static void RegisterInBuild()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            int boot = scenes.FindIndex(s => s.path.EndsWith("/Boot.unity"));
            scenes.Insert(boot + 1, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
