using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>
    /// Pati Arena arayüz kökü: 480x270 tuval, ekranlar, sağdaki künye paneli ve oyun alanı üstündeki sayaç.
    /// Ekran geçişi tek yerden (<see cref="Show"/>), referanstaki show(id) gibi.
    /// </summary>
    public sealed class ArenaUI : MonoBehaviour
    {
        private ArenaApp _app;
        private UIFactory _f;
        private RectTransform _canvas, _stage;
        private UnityEngine.Rendering.Universal.PixelPerfectCamera _ppc;
        private readonly Dictionary<ScreenId, ArenaScreen> _screens = new();
        private HudPanel _hud;
        private BoardOverlay _overlay;

        public ScreenId Current { get; private set; } = ScreenId.None;
        public UIFactory Factory => _f;

        public bool TypingText
        {
            get
            {
                var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                return sel != null && sel.TryGetComponent<TMP_InputField>(out var f) && f.isFocused;
            }
        }

        public void Init(ArenaApp app, UIFactory f)
        {
            _app = app;
            _f = f;
            _canvas = BuildCanvas();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            _overlay = new BoardOverlay(app, f, _canvas);
            _hud = new HudPanel(app, f, _canvas);
            Add(ScreenId.Menu, new MenuScreen());
            Add(ScreenId.Help, new HelpScreen());
            Add(ScreenId.Arena, new ArenaSelectScreen());
            Add(ScreenId.Cats, new CatsScreen());
            Add(ScreenId.Rules, new RulesScreen());
            Add(ScreenId.Round, new RoundScreen());
            Add(ScreenId.Match, new MatchScreen());
            Add(ScreenId.Pause, new PauseScreen());
            Add(ScreenId.Lan, new LanScreen());
            Add(ScreenId.Lobby, new LobbyScreen());
            Add(ScreenId.Wait, new WaitScreen());
        }

        private RectTransform BuildCanvas()
        {
            var go = new GameObject("ArenaCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.layer = 5;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.pixelPerfect = true;
            c.sortingOrder = 10;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            s.scaleFactor = 1;
            s.referencePixelsPerUnit = 16;

            // 480x270 sahne: kameranın tam sayı ölçeği ve ortalamasıyla birebir hizalanır (LateUpdate).
            _stage = UIFactory.Node("Stage", go.transform);
            _stage.anchorMin = _stage.anchorMax = _stage.pivot = Vector2.zero;
            _stage.sizeDelta = new Vector2(480, 270);
            return _stage;
        }

        private void Add(ScreenId id, ArenaScreen s)
        {
            s.Create(_app, _f, _canvas);
            _screens[id] = s;
        }

        public void Show(ScreenId id)
        {
            Current = id;
            foreach (var (k, s) in _screens)
            {
                bool on = k == id;
                if (on) s.Refresh();
                s.Root.gameObject.SetActive(on);
            }
            EventSystem.current?.SetSelectedGameObject(null);
            RefreshHud();
        }

        /// <summary>Açıksa ekranı yeniden kurar (ağdan lobi değişince).</summary>
        public void RefreshScreen(ScreenId id)
        {
            if (Current == id) _screens[id].Refresh();
        }

        public T Get<T>(ScreenId id) where T : ArenaScreen => (T)_screens[id];

        public void RefreshHud() => _hud?.Refresh();

        private void Update()
        {
            float now = Time.time * 1000f;
            if (_screens.TryGetValue(Current, out var s)) s.Tick(now);
            _overlay.Tick();
            _hud.Tick(now);
        }

        /// <summary>Arayüz sahnesini kameranın piksel ölçeğine ve ortasına oturtur (pencere 16:9 olmasa da hizalı).</summary>
        private void LateUpdate()
        {
            if (_ppc == null) _ppc = FindAnyObjectByType<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
            int k = _ppc != null ? Mathf.Max(1, _ppc.pixelRatio) : Mathf.Max(1, Mathf.Min(Screen.width / 480, Screen.height / 270));
            _stage.localScale = new Vector3(k, k, 1);
            _stage.anchoredPosition = new Vector2(Mathf.Floor((Screen.width - 480 * k) / 2f), Mathf.Floor((Screen.height - 270 * k) / 2f));
        }
    }
}
