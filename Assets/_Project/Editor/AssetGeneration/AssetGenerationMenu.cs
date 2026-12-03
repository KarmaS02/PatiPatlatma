using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Tools ▸ Cat Bomber menüsü. Projedeki tüm somut <see cref="SpriteDefinition"/> alt sınıflarını
    /// TypeCache ile bulur — yeni bir sprite eklemek için bu dosyaya dokunmak gerekmez (OCP).
    /// Sıralama isimle yapılır, böylece üretim deterministiktir.
    /// </summary>
    public static class AssetGenerationMenu
    {
        private const string Root = "Tools/Cat Bomber/";

        public static IReadOnlyList<SpriteDefinition> DiscoverSpriteDefinitions() =>
            TypeCache.GetTypesDerivedFrom<SpriteDefinition>()
                .Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .Select(t => (SpriteDefinition)Activator.CreateInstance(t))
                .ToList();

        [MenuItem(Root + "Generate All Assets", priority = 0)]
        public static void GenerateAll()
        {
            GenerateSprites();
            TileAssetGenerator.Generate();
            GameplayAssetGenerator.Generate();
            LevelAssetGenerator.Generate();
            PixelFontGenerator.Generate();
            ProceduralAudioGenerator.Generate();
            UIAssetGenerator.Generate();
            SpriteAtlasGenerator.GenerateAll();
        }

        [MenuItem(Root + "Generate Tiles", priority = 21)]
        public static void GenerateTiles() => TileAssetGenerator.Generate();

        [MenuItem(Root + "Generate Sprites", priority = 20)]
        public static void GenerateSprites()
        {
            var builder = new SpriteSheetBuilder();
            var defs = DiscoverSpriteDefinitions();
            var created = new List<string>();

            // StartAssetEditing kullanılmıyor: dilimleme, PNG'nin hemen import edilmiş olmasını gerektirir.
            for (int i = 0; i < defs.Count; i++)
            {
                var def = defs[i];
                EditorUtility.DisplayProgressBar("Pati Patlatma", $"Sprite: {def.AssetName}", (float)i / defs.Count);
                try
                {
                    created.Add(builder.Build(def));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[AssetGen] {def.AssetName} üretilemedi: {e}");
                }
            }

            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetGen] {created.Count}/{defs.Count} sprite üretildi:\n" + string.Join("\n", created));
        }
    }
}
