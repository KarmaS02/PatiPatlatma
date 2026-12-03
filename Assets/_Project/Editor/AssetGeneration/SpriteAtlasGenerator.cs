// [UNITY-SKILL:SPRITEATLAS]
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Sprite Atlas V2 üretimi. Atlaslar elle düzenlenmez: her derlemeden önce (<see cref="SpriteAtlasPrebuild"/>)
    /// klasör tanımlarından yeniden kurulur. Piksel sanat için: Point süzme, mipmap yok, döndürme/sıkı paketleme yok,
    /// alfa genişletme yok, sıkıştırmasız; dolgu 2 piksel. Atlaslar oyunla birlikte gömülü dağıtılır (includeInBuild).
    /// Gruplama çizim sırasına göre: karakterler, bölüm (zemin+nesneler+bombalar+efektler) ve arayüz.
    /// </summary>
    public static class SpriteAtlasGenerator
    {
        public const string SpriteRoot = "Assets/_Project/Sprites";
        public const string AtlasFolder = SpriteRoot + "/SpriteAtlases";

        public static readonly (string name, string[] folders)[] Atlases =
        {
            ("Characters", new[] { "Characters" }),
            ("Level", new[] { "Tiles", "MapObjects", "Bombs", "FX", "PowerUps" }),
            ("UI", new[] { "UI" }),
        };

        public static string AtlasPath(string name) => $"{AtlasFolder}/{name}.spriteatlasv2";

        public static void GenerateAll()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
                Debug.LogWarning("[SpriteAtlas] Paketleyici modu SpriteAtlasV2 yapılamadı.");

            Directory.CreateDirectory(AtlasFolder);
            foreach (var (name, folders) in Atlases) CreateAtlas(name, folders);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SpriteAtlas] {Atlases.Length} atlas üretildi.");
        }

        private static void CreateAtlas(string name, string[] folders)
        {
            string path = AtlasPath(name);
            var packables = new List<Object>();
            foreach (var folder in folders)
            {
                var asset = AssetDatabase.LoadAssetAtPath<DefaultAsset>($"{SpriteRoot}/{folder}");
                if (asset != null) packables.Add(asset);
                else Debug.LogWarning($"[SpriteAtlas] Klasör yok: {SpriteRoot}/{folder}");
            }

            var atlas = new SpriteAtlasAsset();
            atlas.Add(packables.ToArray());
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.includeInBuild = true;

            var packing = importer.packingSettings;
            packing.padding = 2;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.enableAlphaDilation = false;
            importer.packingSettings = packing;

            var texture = importer.textureSettings;
            texture.filterMode = FilterMode.Point;
            texture.generateMipMaps = false;
            texture.sRGB = true;
            texture.readable = false;
            importer.textureSettings = texture;

            var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.maxTextureSize = 2048;
            importer.SetPlatformSettings(platform);

            importer.SaveAndReimport();
        }
    }

    /// <summary>Her oyuncu derlemesinden önce atlasları yeniden üretir (elle bakım gerekmez).</summary>
    public sealed class SpriteAtlasPrebuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => SpriteAtlasGenerator.GenerateAll();
    }
}
