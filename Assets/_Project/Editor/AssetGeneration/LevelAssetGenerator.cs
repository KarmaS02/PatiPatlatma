using System.Collections.Generic;
using System.IO;
using System.Linq;
using PatiPatlatma.Data;
using PatiPatlatma.Entities;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.MapObjects;
using PatiPatlatma.PowerUps;
using PatiPatlatma.PowerUps.Effects;
using PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Faz 3 asset'leri: oyuncu ve harita objesi prefab'ları, power-up verileri, ganimet tablosu,
    /// tema ve bölüm verileri. Var olan asset'ler aynı yolda güncellenir (GUID ve referanslar korunur).
    /// </summary>
    public static class LevelAssetGenerator
    {
        public const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        public const string MapObjectPrefabFolder = "Assets/_Project/Prefabs/MapObjects";
        public const string PowerUpPrefabPath = "Assets/_Project/Prefabs/PowerUps/PowerUp.prefab";
        public const string PowerUpFolder = "Assets/_Project/ScriptableObjects/PowerUps";
        public const string LevelFolder = "Assets/_Project/ScriptableObjects/Levels";
        public const string ThemePath = LevelFolder + "/CatHouseTheme.asset";
        public const string LootTablePath = PowerUpFolder + "/DefaultLoot.asset";
        public const string PlayerConfigPath = "Assets/_Project/ScriptableObjects/Config/PlayerConfig.asset";
        private const string InputActionsPath = "Assets/_Project/Input/GameControls.inputactions";

        public const string TestLevelId = "Level_Test";
        public const string FirstLevelId = "Level_01";

        private const int PortalSortingOrder = 1;
        private const int MapObjectSortingOrder = 2;
        private const int PowerUpSortingOrder = 3;
        private const int PlayerSortingOrder = 10;

        // Sınıf düzeni korunan boş test haritası: oyuncu (1,11)'de, 11. satır sütunsuz koridor.
        public const string TestLayout =
            "WWWWWWWWWWWWWWW\n" +
            "WP____________W\n" +
            "W_#_#_#_#_#_#_W\n" +
            "W_____________W\n" +
            "W_#_#_#_#_#_#_W\n" +
            "W_____________W\n" +
            "W_#_#_#_#_#_#_W\n" +
            "W_____________W\n" +
            "W_#_#_#_#_#_#_W\n" +
            "W_____________W\n" +
            "W_#_#_#_#_#_#_W\n" +
            "W_____________W\n" +
            "WWWWWWWWWWWWWWW";

        public const string FirstLayout =
            "WWWWWWWWWWWWWWW\n" +
            "WP_.........a.W\n" +
            "W_#.#.#.#.#.#.W\n" +
            "W.....o.......W\n" +
            "W.#.#.#.#.#.#.W\n" +
            "W..b....F...o.W\n" +
            "W.#.#.#x#.#.#.W\n" +
            "W.o.....x....bW\n" +
            "W.#.#.#.#.#.#.W\n" +
            "W.......o.....W\n" +
            "W.#.#.#.#.#.#_W\n" +
            "W.a.........__W\n" +
            "WWWWWWWWWWWWWWW";

        [MenuItem("Tools/Cat Bomber/Generate Level Assets", priority = 23)]
        public static void Generate()
        {
            foreach (var folder in new[] { "Assets/_Project/Prefabs/Player", MapObjectPrefabFolder, "Assets/_Project/Prefabs/PowerUps", PowerUpFolder + "/Effects", LevelFolder })
                Directory.CreateDirectory(folder);

            var loot = CreateLootTable(CreatePowerUps());
            var theme = CreateTheme();
            CreateLevel(TestLevelId, "Test Odası", theme, TestLayout, density: 0f, seed: 0, time: 0f, loot);
            CreateLevel(FirstLevelId, "Oturma Odası", theme, FirstLayout, density: 0.45f, seed: 7, time: 180f, loot);

            AssetDatabase.SaveAssets();
            Debug.Log("[AssetGen] Oyuncu, harita objeleri, power-up'lar, tema ve bölümler üretildi.");
        }

        public static LevelData LoadLevel(string id) => AssetDatabase.LoadAssetAtPath<LevelData>($"{LevelFolder}/{id}.asset");

        // ---------- Power-up'lar ----------

        private static List<PowerUpData> CreatePowerUps()
        {
            var specs = new (string Id, string Name, System.Type Effect, float Weight)[]
            {
                ("Catnip", "Kedi Otu", typeof(SpeedEffect), 1f),
                ("ExtraYarn", "Ekstra Yün", typeof(BombCountEffect), 1.2f),
                ("MilkBowl", "Süt Kasesi", typeof(RangeEffect), 1.2f),
                ("BellCollar", "Çıngıraklı Tasma", typeof(ShieldEffect), 0.6f),
                ("Paw", "Pati", typeof(KickEffect), 0.6f),
            };

            var list = new List<PowerUpData>();
            foreach (var s in specs)
            {
                var effect = (PowerUpEffect)LoadOrCreate($"{PowerUpFolder}/Effects/{s.Effect.Name}.asset", s.Effect);
                var data = (PowerUpData)LoadOrCreate($"{PowerUpFolder}/{s.Id}.asset", typeof(PowerUpData));
                data.EditorConfigure(s.Name, Spr("PowerUps/PowerUps.png", $"PowerUps_{s.Id}"), effect, s.Weight);
                EditorUtility.SetDirty(data);
                list.Add(data);
            }

            return list;
        }

        private static LootTable CreateLootTable(IEnumerable<PowerUpData> powerUps)
        {
            var loot = (LootTable)LoadOrCreate(LootTablePath, typeof(LootTable));
            loot.EditorConfigure(0.4f, powerUps);
            EditorUtility.SetDirty(loot);
            return loot;
        }

        // ---------- Prefab'lar ----------

        private static LevelTheme CreateTheme()
        {
            var box = MapObjectPrefab<DestructibleBlock>("CardboardBox", Spr("MapObjects/CardboardBox.png", "CardboardBox_Intact"), MapObjectSortingOrder,
                so => so.FindProperty("brokenSprite").objectReferenceValue = Spr("MapObjects/CardboardBox.png", "CardboardBox_Broken"));
            var barrel = MapObjectPrefab<ExplosiveBarrel>("MilkCarton", Spr("MapObjects/MilkCarton.png", "MilkCarton"), MapObjectSortingOrder);
            var chair = MapObjectPrefab<IndestructibleWall>("Armchair", Spr("MapObjects/Armchair.png", "Armchair"), MapObjectSortingOrder);
            var doors = new[] { "Orange", "Blue", "Green", "Purple" }.Select(c => Spr("MapObjects/CatDoor.png", $"CatDoor_{c}")).ToArray();
            var portal = MapObjectPrefab<PortalTile>("CatDoor", doors[0], PortalSortingOrder);
            var powerUp = SavePrefab<PowerUp>(PowerUpPrefabPath, "PowerUp", Spr("PowerUps/PowerUps.png", "PowerUps_Catnip"), PowerUpSortingOrder);
            var player = CreatePlayerPrefab();

            var theme = (LevelTheme)LoadOrCreate(ThemePath, typeof(LevelTheme));
            theme.EditorConfigure(
                AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.FloorRuleTilePath),
                AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.BookshelfTilePath),
                AssetDatabase.LoadAssetAtPath<TileBase>(TileAssetGenerator.BorderWallTilePath),
                AssetDatabase.LoadAssetAtPath<FlameSpriteLibrary>(GameplayAssetGenerator.FlameLibraryPath),
                player, box, barrel, chair, portal, powerUp, doors);
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static T MapObjectPrefab<T>(string id, Sprite sprite, int order, System.Action<SerializedObject> extra = null) where T : Component =>
            SavePrefab<T>($"{MapObjectPrefabFolder}/{id}.prefab", id, sprite, order, extra);

        private static T SavePrefab<T>(string path, string name, Sprite sprite, int order, System.Action<SerializedObject> extra = null) where T : Component
        {
            var go = new GameObject(name);
            try
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = order;
                var component = go.AddComponent<T>();
                if (extra != null)
                {
                    var so = new SerializedObject(component);
                    extra(so);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<T>();
        }

        private static Player CreatePlayerPrefab()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Sprites/Characters/Cat.png")
                .OfType<Sprite>().ToDictionary(s => s.name);

            var go = new GameObject("Player");
            try
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites["Cat_Down_Idle"];
                renderer.sortingOrder = PlayerSortingOrder;

                go.AddComponent<PlayerInputHandler>().SetActions(AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath));
                var player = go.AddComponent<Player>(); // GridMover RequireComponent ile eklenir
                player.SetConfig(LoadOrCreatePlayerConfig());
                player.SetBombTypes(GameplayAssetGenerator.LoadBombData());
                go.AddComponent<CharacterAnimator>().Configure(player,
                    Frames(sprites, "Down"), Frames(sprites, "Up"), Frames(sprites, "Side"), sprites["Cat_Down_Dead"]);

                PrefabUtility.SaveAsPrefabAsset(go, PlayerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath).GetComponent<Player>();
        }

        private static DirectionalFrames Frames(IReadOnlyDictionary<string, Sprite> sprites, string dir) => new()
        {
            idle = sprites[$"Cat_{dir}_Idle"],
            walk = new[] { sprites[$"Cat_{dir}_Walk1"], sprites[$"Cat_{dir}_Idle"], sprites[$"Cat_{dir}_Walk2"], sprites[$"Cat_{dir}_Idle"] },
        };

        private static PlayerConfig LoadOrCreatePlayerConfig() => (PlayerConfig)LoadOrCreate(PlayerConfigPath, typeof(PlayerConfig));

        // ---------- Bölümler ----------

        private static void CreateLevel(string id, string displayName, LevelTheme theme, string layout, float density, int seed, float time, LootTable loot)
        {
            var level = (LevelData)LoadOrCreate($"{LevelFolder}/{id}.asset", typeof(LevelData));
            level.EditorConfigure(displayName, theme, layout, density, seed, safe: 2, time, loot, GameplayAssetGenerator.LoadBombData());
            level.ParseLayout(); // geçersiz harita üretim anında yakalansın
            EditorUtility.SetDirty(level);
        }

        // ---------- Yardımcılar ----------

        private static Sprite Spr(string file, string name) => TileAssetGenerator.LoadSprite(file, name);

        private static ScriptableObject LoadOrCreate(string path, System.Type type)
        {
            var asset = AssetDatabase.LoadAssetAtPath(path, type) as ScriptableObject;
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
