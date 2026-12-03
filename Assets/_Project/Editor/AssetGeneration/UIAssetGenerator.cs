using System.IO;
using PatiPatlatma.Core.Events;
using PatiPatlatma.Data;
using PatiPatlatma.GameFlow;
using PatiPatlatma.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Faz 5 asset'leri: olay kanalları, bölüm kataloğu ve Resources/GameManager.prefab (yönetici + EventSystem +
    /// bütün ekranlar). Kanvas 480x270 referansla ölçeklenir; 1 kanvas birimi = 1 oyun pikseli, sprite PPU'su 16 olduğu
    /// için referencePixelsPerUnit de 16'dır (9-dilim kenarları piksel piksel çizilir).
    /// </summary>
    public static class UIAssetGenerator
    {
        public const string EventsFolder = "Assets/_Project/ScriptableObjects/Events";
        public const string ChannelsPath = EventsFolder + "/GameEventChannels.asset";
        public const string CatalogPath = LevelAssetGenerator.LevelFolder + "/LevelCatalog.asset";
        public const string ResourcesFolder = "Assets/_Project/Resources";
        public const string GameManagerPrefabPath = ResourcesFolder + "/" + GameManager.ResourcePath + ".prefab";
        public const string MenuSceneName = "MainMenu";
        public const string GameplaySceneName = "Gameplay";

        private static readonly Color Ink = new Color32(0x3A, 0x2E, 0x3F, 0xFF);
        private static readonly Color Cream = new Color32(0xFC, 0xE8, 0xC8, 0xFF);
        private static readonly Color Orange = new Color32(0xF2, 0x91, 0x3D, 0xFF);
        private static readonly Color Gold = new Color32(0xF7, 0xD1, 0x54, 0xFF);
        private static readonly Color Dim = new(0.08f, 0.05f, 0.1f, 0.6f);

        private static TMP_FontAsset _font;

        [MenuItem("Tools/Cat Bomber/Generate UI", priority = 25)]
        public static void Generate()
        {
            Directory.CreateDirectory(EventsFolder);
            Directory.CreateDirectory(ResourcesFolder);

            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontGenerator.FontPath);
            if (_font == null) _font = PixelFontGenerator.Generate();

            var channels = CreateChannels();
            var catalog = CreateCatalog();
            CreateGameManagerPrefab(channels, catalog);

            AssetDatabase.SaveAssets();
            Debug.Log("[AssetGen] Olay kanalları, bölüm kataloğu ve GameManager/UI prefab'ı üretildi.");
        }

        // ---------- Veri ----------

        private static GameEventChannels CreateChannels()
        {
            var channels = LoadOrCreate<GameEventChannels>(ChannelsPath);
            channels.Configure(
                LoadOrCreate<GameStateGameEvent>(EventPath("OnStateChanged")),
                LoadOrCreate<IntGameEvent>(EventPath("OnScoreChanged")),
                LoadOrCreate<IntGameEvent>(EventPath("OnHighScoreChanged")),
                LoadOrCreate<IntGameEvent>(EventPath("OnHealthChanged")),
                LoadOrCreate<BombDataGameEvent>(EventPath("OnBombTypeChanged")),
                LoadOrCreate<StatsGameEvent>(EventPath("OnStatsChanged")),
                LoadOrCreate<IntGameEvent>(EventPath("OnEnemyKilled")),
                LoadOrCreate<FloatGameEvent>(EventPath("OnTimerTick")),
                LoadOrCreate<StringGameEvent>(EventPath("OnLevelStarted")));
            channels.ConfigureFeedback(
                LoadOrCreate<SoundGameEvent>(EventPath("OnSound")),
                LoadOrCreate<FloatGameEvent>(EventPath("OnCameraShake")));
            EditorUtility.SetDirty(channels);
            return channels;
        }

        private static string EventPath(string name) => $"{EventsFolder}/{name}.asset";

        private static LevelCatalog CreateCatalog()
        {
            var catalog = LoadOrCreate<LevelCatalog>(CatalogPath);
            var levels = new System.Collections.Generic.List<LevelData>();
            foreach (var id in LevelAssetGenerator.CampaignLevelIds)
            {
                var level = LevelAssetGenerator.LoadLevel(id);
                if (level != null) levels.Add(level);
            }

            catalog.Configure(levels.ToArray(), MenuSceneName, GameplaySceneName);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        // ---------- Prefab ----------

        private static void CreateGameManagerPrefab(GameEventChannels channels, LevelCatalog catalog)
        {
            var root = new GameObject(GameManager.ResourcePath);
            try
            {
                var manager = root.AddComponent<GameManager>();
                var so = new SerializedObject(manager);
                so.FindProperty("channels").objectReferenceValue = channels;
                so.FindProperty("catalog").objectReferenceValue = catalog;
                so.FindProperty("playerConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PlayerConfig>(LevelAssetGenerator.PlayerConfigPath);
                so.ApplyModifiedPropertiesWithoutUndo();

                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.transform.SetParent(root.transform, false);
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

                CreateAudio(root.transform, channels);

                var canvas = CreateCanvas(root.transform);
                var menu = BuildMainMenu(canvas);
                var hud = BuildHud(canvas);
                var pause = BuildPause(canvas);
                var result = BuildResult(canvas);
                canvas.gameObject.AddComponent<ScreenRouter>().Configure(channels, menu, hud, pause, result);

                PrefabUtility.SaveAsPrefabAsset(root, GameManagerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Ses çalar: müzik, UI ve 8'li efekt havuzu. Her kaynak mikserin ilgili grubuna (public outputAudioMixerGroup)
        /// bağlanır; mikser yoksa kaynaklar doğrudan dinleyiciye gider.
        /// </summary>
        private static void CreateAudio(Transform parent, GameEventChannels channels)
        {
            const int sfxVoices = 8;
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);

            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(ProceduralAudioGenerator.MixerPath);
            var music = AddSource(go, FindGroup(mixer, "Music"));
            var ui = AddSource(go, FindGroup(mixer, "UI"));
            var sfx = new AudioSource[sfxVoices];
            var sfxGroup = FindGroup(mixer, "SFX");
            for (int i = 0; i < sfxVoices; i++) sfx[i] = AddSource(go, sfxGroup);

            var library = AssetDatabase.LoadAssetAtPath<PatiPatlatma.Audio.SoundLibrary>(ProceduralAudioGenerator.LibraryPath);
            if (library == null) Debug.LogWarning("[AssetGen] SoundLibrary yok; önce ses üretimi çalışmalı.");
            go.AddComponent<PatiPatlatma.Audio.AudioService>().Configure(channels, library, music, ui, sfx);
        }

        private static AudioSource AddSource(GameObject go, UnityEngine.Audio.AudioMixerGroup group)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            return source;
        }

        private static UnityEngine.Audio.AudioMixerGroup FindGroup(UnityEngine.Audio.AudioMixer mixer, string name)
        {
            if (mixer == null) return null;
            foreach (var group in mixer.FindMatchingGroups(""))
                if (group.name == name) return group;
            Debug.LogWarning($"[AssetGen] Mikserde '{name}' grubu yok.");
            return null;
        }

        private static RectTransform CreateCanvas(Transform parent)
        {
            var go = new GameObject("GameUI", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 10;

            var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Core.GameConstants.ReferenceResolution.x, Core.GameConstants.ReferenceResolution.y);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = Core.GameConstants.PixelsPerUnit;
            return (RectTransform)go.transform;
        }

        // ---------- Ekranlar ----------

        private static MainMenuScreen BuildMainMenu(RectTransform canvas)
        {
            var screen = Screen<MainMenuScreen>("MainMenu", canvas);
            var rt = (RectTransform)screen.transform;

            var cat = Img("Cat", rt, Spr("Characters/Cat.png", "Cat_Down_Idle"), Color.white);
            Place(cat, new Vector2(0.5f, 0.5f), new Vector2(0, 62), new Vector2(64, 64));

            ShadowText("Title", rt, "PATİ PATLATMA", 24, Orange, new Vector2(0, 14), new Vector2(400, 32));
            Text("Subtitle", rt, "kedi temalı bomba macerası", 8, Ink, new Vector2(0, -10), new Vector2(400, 13));

            var play = MakeButton("PlayButton", rt, "OYNA", new Vector2(0, -34));
            var quit = MakeButton("QuitButton", rt, "ÇIKIŞ", new Vector2(0, -60));
            var high = ShadowText("HighScore", rt, "EN YÜKSEK SKOR: 0", 8, Gold, new Vector2(0, -84), new Vector2(300, 13));

            // Kontroller açık zemin üstünde okunsun diye koyu şeritte.
            var strip = Img("ControlsBar", rt, Spr("UI/UIBar.png", "UIBar"), Color.white, sliced: true);
            Stretch(strip, top: false, height: 20);
            Text("Controls", strip.rectTransform, "WASD/OKLAR: HAREKET   BOŞLUK: BOMBA   Q: BOMBA SEÇ   ESC: DURAKLAT", 8, Cream, Vector2.zero, new Vector2(470, 13));

            screen.Configure(play, quit, high);
            SetFirstSelected(screen, play);
            return screen;
        }

        private static HudScreen BuildHud(RectTransform canvas)
        {
            var screen = Screen<HudScreen>("HUD", canvas);
            screen.gameObject.AddComponent<Canvas>(); // sık değişen metinler ayrı kanvasta: yeniden çizim yalnız HUD'u etkiler
            var rt = (RectTransform)screen.transform;

            // Üst şerit
            var barImage = Img("TopBar", rt, Spr("UI/UIBar.png", "UIBar"), Color.white, sliced: true);
            Stretch(barImage, top: true, height: 22);
            var bar = barImage.rectTransform;

            var lifeIcon = Icon("LifeIcon", bar, "UIIcons_Life", new Vector2(0, 0.5f), new Vector2(6, 0));
            var lives = Text("Lives", bar, "x3", 8, Cream, Vector2.zero, new Vector2(24, 13), TextAlignmentOptions.MidlineLeft);
            Place(lives.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(24, 13), new Vector2(0, 0.5f));
            _ = lifeIcon;

            Icon("ScoreIcon", bar, "UIIcons_Star", new Vector2(0, 0.5f), new Vector2(52, 0));
            var score = Text("Score", bar, "000000", 8, Gold, Vector2.zero, new Vector2(48, 13), TextAlignmentOptions.MidlineLeft);
            Place(score.rectTransform, new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(48, 13), new Vector2(0, 0.5f));

            var clock = Icon("ClockIcon", bar, "UIIcons_Clock", new Vector2(0.5f, 0.5f), new Vector2(-30, 0));
            _ = clock;
            var timer = Text("Timer", bar, "3:00", 8, Color.white, Vector2.zero, new Vector2(40, 13), TextAlignmentOptions.MidlineLeft);
            Place(timer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-12, 0), new Vector2(40, 13), new Vector2(0, 0.5f));

            var level = Text("Level", bar, "BÖLÜM", 8, Cream, Vector2.zero, new Vector2(120, 13), TextAlignmentOptions.MidlineRight);
            Place(level.rectTransform, new Vector2(1, 0.5f), new Vector2(-52, 0), new Vector2(120, 13), new Vector2(1, 0.5f));
            Icon("EnemyIcon", bar, "UIIcons_Enemy", new Vector2(1, 0.5f), new Vector2(-46, 0), new Vector2(0, 0.5f));
            var enemies = Text("Enemies", bar, "x0", 8, Cream, Vector2.zero, new Vector2(24, 13), TextAlignmentOptions.MidlineLeft);
            Place(enemies.rectTransform, new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(24, 13), new Vector2(0, 0.5f));

            // Alt-sol bomba kutusu
            var box = Img("BombBar", rt, Spr("UI/UIBar.png", "UIBar"), Color.white, sliced: true);
            Place(box.rectTransform, new Vector2(0, 0), new Vector2(4, 4), new Vector2(210, 24), new Vector2(0, 0));
            var bombIcon = Img("BombIcon", box.rectTransform, null, Color.white);
            Place(bombIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(16, 16), new Vector2(0, 0.5f));
            var bombName = Text("BombName", box.rectTransform, "YÜN YUMAĞI", 8, Cream, Vector2.zero, new Vector2(96, 13), TextAlignmentOptions.MidlineLeft);
            Place(bombName.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(96, 13), new Vector2(0, 0.5f));
            var count = Text("BombCount", box.rectTransform, "1/1", 8, Gold, Vector2.zero, new Vector2(24, 13), TextAlignmentOptions.MidlineLeft);
            Place(count.rectTransform, new Vector2(0, 0.5f), new Vector2(118, 0), new Vector2(24, 13), new Vector2(0, 0.5f));
            Icon("RangeIcon", box.rectTransform, "UIIcons_Range", new Vector2(0, 0.5f), new Vector2(140, 0));
            var range = Text("Range", box.rectTransform, "2", 8, Cream, Vector2.zero, new Vector2(10, 13), TextAlignmentOptions.MidlineLeft);
            Place(range.rectTransform, new Vector2(0, 0.5f), new Vector2(157, 0), new Vector2(10, 13), new Vector2(0, 0.5f));
            var shield = Img("ShieldIcon", box.rectTransform, Spr("PowerUps/PowerUps.png", "PowerUps_BellCollar"), Color.white);
            Place(shield.rectTransform, new Vector2(0, 0.5f), new Vector2(170, 0), new Vector2(16, 16), new Vector2(0, 0.5f));
            var kick = Img("KickIcon", box.rectTransform, Spr("PowerUps/PowerUps.png", "PowerUps_Paw"), Color.white);
            Place(kick.rectTransform, new Vector2(0, 0.5f), new Vector2(188, 0), new Vector2(16, 16), new Vector2(0, 0.5f));

            screen.Configure(level, lives, score, timer, enemies, bombIcon, bombName, count, range, shield.gameObject, kick.gameObject);
            return screen;
        }

        private static PauseScreen BuildPause(RectTransform canvas)
        {
            var screen = Screen<PauseScreen>("Pause", canvas);
            var panel = Panel(screen.transform as RectTransform, new Vector2(180, 124));
            Text("Title", panel, "DURAKLATILDI", 16, Ink, new Vector2(0, 40), new Vector2(170, 20));
            var resume = MakeButton("ResumeButton", panel, "DEVAM", new Vector2(0, 10));
            var restart = MakeButton("RestartButton", panel, "YENİDEN BAŞLA", new Vector2(0, -16));
            var menu = MakeButton("MenuButton", panel, "ANA MENÜ", new Vector2(0, -42));
            screen.Configure(resume, restart, menu);
            SetFirstSelected(screen, resume);
            return screen;
        }

        private static ResultScreen BuildResult(RectTransform canvas)
        {
            var screen = Screen<ResultScreen>("Result", canvas);
            var panel = Panel(screen.transform as RectTransform, new Vector2(200, 132));
            var title = ShadowText("Title", panel, "TEBRİKLER!", 16, Orange, new Vector2(0, 44), new Vector2(190, 20));
            var score = Text("Score", panel, "SKOR: 0", 8, Ink, new Vector2(0, 22), new Vector2(190, 13));
            var high = Text("HighScore", panel, "EN YÜKSEK: 0", 8, Ink, new Vector2(0, 9), new Vector2(190, 13));
            var primary = MakeButton("PrimaryButton", panel, "SONRAKİ BÖLÜM", new Vector2(0, -20));
            var menu = MakeButton("MenuButton", panel, "ANA MENÜ", new Vector2(0, -46));
            screen.Configure(title, score, high, primary, primary.GetComponentInChildren<TMP_Text>(), menu);
            SetFirstSelected(screen, primary);
            return screen;
        }

        // ---------- Yapı taşları ----------

        private static T Screen<T>(string name, RectTransform canvas) where T : UIScreen
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = canvas.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvas, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go.AddComponent<T>();
        }

        /// <summary>Ekranı karartan arka plan + ortada krem panel. Karartma tıklamaları yutar (alttaki oyuna geçmez).</summary>
        private static RectTransform Panel(RectTransform screen, Vector2 size)
        {
            var dim = Img("Dim", screen, null, Dim);
            dim.raycastTarget = true;
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;

            var panel = Img("Panel", screen, Spr("UI/UIPanel.png", "UIPanel"), Color.white, sliced: true);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return panel.rectTransform;
        }

        private static Button MakeButton(string name, RectTransform parent, string label, Vector2 pos)
        {
            var image = Img(name, parent, Spr("UI/UIButton.png", "UIButton"), Color.white, sliced: true);
            image.raycastTarget = true;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(124, 22));

            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.7f, 0.7f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;

            var text = Text("Label", image.rectTransform, label, 8, Ink, new Vector2(0, 1), new Vector2(120, 13));
            text.raycastTarget = false;
            return button;
        }

        private static Image Img(string name, RectTransform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        private static Image Icon(string name, RectTransform parent, string iconName, Vector2 anchor, Vector2 pos, Vector2? pivot = null)
        {
            var image = Img(name, parent, Spr("UI/UIIcons.png", iconName), Color.white);
            Place(image.rectTransform, anchor, pos, new Vector2(16, 16), pivot ?? new Vector2(0, 0.5f));
            return image;
        }

        private static TMP_Text Text(string name, RectTransform parent, string content, int size, Color color, Vector2 pos, Vector2 box,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.text = content;
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), pos, box);
            return text;
        }

        /// <summary>Bitmap shader'da dış çizgi yok: koyu kopya bir piksel aşağı-sağa kaydırılarak gölge verilir.</summary>
        private static TMP_Text ShadowText(string name, RectTransform parent, string content, int size, Color color, Vector2 pos, Vector2 box)
        {
            int px = size / PixelFontGenerator.PointSize; // yazı ölçeğinde bir piksel
            var shadow = Text(name + "Shadow", parent, content, size, Ink, pos + new Vector2(px, -px), box);
            var text = Text(name, parent, content, size, color, pos, box);
            text.gameObject.AddComponent<TextShadowSync>().Configure(shadow);
            return text;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static void Place(Image image, Vector2 anchor, Vector2 pos, Vector2 size) => Place(image.rectTransform, anchor, pos, size);

        private static void Stretch(Image image, bool top, float height)
        {
            var rt = image.rectTransform;
            rt.anchorMin = new Vector2(0, top ? 1 : 0);
            rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(0.5f, top ? 1 : 0);
            rt.sizeDelta = new Vector2(0, height);
            rt.anchoredPosition = Vector2.zero;
        }

        private static void SetFirstSelected(UIScreen screen, UnityEngine.UI.Selectable selectable)
        {
            var so = new SerializedObject(screen);
            so.FindProperty("firstSelected").objectReferenceValue = selectable;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Spr(string file, string name) => TileAssetGenerator.LoadSprite(file, name);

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
