using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PatiPatlatma.Bombs;
using PatiPatlatma.Data;
using UnityEditor;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Üretilmiş sprite'lardan oynanış asset'lerini kurar: alev kütüphanesi, bomba prefab'ları ve BombData'lar.
    /// Var olan asset'ler aynı yolda güncellenir (GUID korunur).
    /// </summary>
    public static class GameplayAssetGenerator
    {
        public const string BombDataFolder = "Assets/_Project/ScriptableObjects/Bombs";
        public const string BombPrefabFolder = "Assets/_Project/Prefabs/Bombs";
        public const string FlameLibraryPath = "Assets/_Project/ScriptableObjects/Config/FlameSpriteLibrary.asset";

        private const int BombSortingOrder = 8;

        /// <summary>Oyundaki bomba tipleri; sıra oyuncunun çantasındaki döngü sırasıdır.</summary>
        private static readonly BombSpec[] Specs =
        {
            new("YarnBomb", "Yün Yumağı", typeof(StandardBomb), fuse: 2.5f, rangeMod: 0, damage: 1, ExplosionVisual.Fire),
            new("IceFish", "Donmuş Balık", typeof(IceBomb), fuse: 2.5f, rangeMod: 0, damage: 0, ExplosionVisual.Ice, freeze: 3f),
            new("LaserPointer", "Lazer İşaretçi", typeof(PiercingBomb), fuse: 2f, rangeMod: 1, damage: 1, ExplosionVisual.Laser, pierce: 2),
            new("MouseTrap", "Fare Kapanı", typeof(Mine), fuse: 1f, rangeMod: -1, damage: 1, ExplosionVisual.Fire, arm: 1f),
        };

        public static IEnumerable<string> BombDataPaths => Specs.Select(s => $"{BombDataFolder}/{s.Id}.asset");

        [MenuItem("Tools/Cat Bomber/Generate Gameplay Assets", priority = 22)]
        public static void Generate()
        {
            Directory.CreateDirectory(BombDataFolder);
            Directory.CreateDirectory(BombPrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(FlameLibraryPath)!);

            CreateFlameLibrary();
            foreach (var spec in Specs) CreateBomb(spec);

            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetGen] Alev kütüphanesi ve {Specs.Length} bomba tipi üretildi.");
        }

        public static BombData[] LoadBombData() =>
            BombDataPaths.Select(AssetDatabase.LoadAssetAtPath<BombData>).Where(d => d != null).ToArray();

        private static void CreateFlameLibrary()
        {
            var library = LoadOrCreate<FlameSpriteLibrary>(FlameLibraryPath);
            library.SetSets(new List<FlameSpriteLibrary.FlameSet>
            {
                FlameSet(ExplosionVisual.Fire, "ExplosionFire"),
                FlameSet(ExplosionVisual.Ice, "ExplosionIce"),
                FlameSet(ExplosionVisual.Laser, "ExplosionLaser"),
            });
            EditorUtility.SetDirty(library);
        }

        private static FlameSpriteLibrary.FlameSet FlameSet(ExplosionVisual visual, string sheet) => new()
        {
            visual = visual,
            center = Frames($"FX/{sheet}.png", sheet, "Center"),
            arm = Frames($"FX/{sheet}.png", sheet, "Arm"),
            end = Frames($"FX/{sheet}.png", sheet, "End"),
        };

        private static Sprite[] Frames(string file, string sheet, string segment) =>
            Enumerable.Range(0, 3).Select(i => TileAssetGenerator.LoadSprite(file, $"{sheet}_{segment}_{i}")).ToArray();

        private static void CreateBomb(BombSpec spec)
        {
            var frames = new[]
            {
                TileAssetGenerator.LoadSprite($"Bombs/{spec.Id}.png", $"{spec.Id}_0"),
                TileAssetGenerator.LoadSprite($"Bombs/{spec.Id}.png", $"{spec.Id}_1"),
            };

            // Prefab: SpriteRenderer + Bomb alt sınıfı (+ RequireComponent ile GridMover) + BombVisual
            string prefabPath = $"{BombPrefabFolder}/{spec.Id}.prefab";
            var go = new GameObject(spec.Id);
            try
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = frames[0];
                renderer.sortingOrder = BombSortingOrder;
                var bomb = (Bomb)go.AddComponent(spec.Type);
                go.AddComponent<BombVisual>().Configure(bomb, frames);
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Bomb>();
            var data = LoadOrCreate<BombData>($"{BombDataFolder}/{spec.Id}.asset");
            data.EditorConfigure(spec.DisplayName, frames[0], prefab, spec.Fuse, spec.RangeMod, spec.Damage,
                spec.Visual, spec.Freeze, spec.Pierce, spec.Arm);
            EditorUtility.SetDirty(data);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private readonly struct BombSpec
        {
            public readonly string Id, DisplayName;
            public readonly Type Type;
            public readonly float Fuse, Freeze, Arm;
            public readonly int RangeMod, Damage, Pierce;
            public readonly ExplosionVisual Visual;

            public BombSpec(string id, string displayName, Type type, float fuse, int rangeMod, int damage,
                ExplosionVisual visual, float freeze = 0f, int pierce = 0, float arm = 0f)
            {
                Id = id;
                DisplayName = displayName;
                Type = type;
                Fuse = fuse;
                RangeMod = rangeMod;
                Damage = damage;
                Visual = visual;
                Freeze = freeze;
                Pierce = pierce;
                Arm = arm;
            }
        }
    }
}
