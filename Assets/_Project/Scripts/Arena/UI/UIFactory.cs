using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>Kedi evi renkleri (referans CSS :root).</summary>
    public static class Pal
    {
        public static readonly Color32 Paper = H(0xf4e7cf), Stripe = H(0xecdbbd), Ink = H(0x3a2516), Mute = H(0x7a5a40),
            Wood = H(0x8a5a33), Wood2 = H(0x5e3a1f), Card = H(0xfffaf0), Box = H(0xd89c5b), BoxHi = H(0xe9b77a),
            Yarn = H(0xe0507f), Mus = H(0xf2b134), Cream = H(0xfff4dd), Msg = H(0x8a1f3c), Text2 = H(0x4d3220),
            Tape = new(0xf1, 0xdc, 0xab, 0xd9), On = H(0xfff2c2), White = H(0xffffff);

        public static readonly Color32[] Diff = { H(0xc6ebc0), H(0xfde7a6), H(0xffc29a), H(0xf59ab4) };

        public static Color32 H(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }

    public enum BtnStyle { Mustard, Alt, Pink }

    /// <summary>
    /// Arayüz parçalarını koddan kuran fabrika (CLAUDE.md UIFactory planı): katmanlı görüntülerle (gölge, mürekkep
    /// kenar, dolgu) kart, tabela ve buton. Tüm boyutlar 480x270 referans tuvalinde piksel.
    /// </summary>
    public sealed class UIFactory
    {
        public readonly TMP_FontAsset Font;
        private static Sprite _white;

        public UIFactory(TMP_FontAsset font) => Font = font;

        public static Sprite White
        {
            get
            {
                if (_white != null) return _white;
                var t = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                t.SetPixel(0, 0, Color.white);
                t.Apply();
                return _white = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 16);
            }
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Çapa = pivot = <paramref name="anchor"/>; konum ve boyut piksel.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Img(Transform parent, Color color, Sprite sprite = null, string name = "Img")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : White;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null) img.preserveAspect = true;
            return img;
        }

        /// <summary>Gölge + mürekkep kenar + dolgu. Dönen düğümün içine içerik konur (dolgunun içi).</summary>
        public static RectTransform Box(Transform parent, Color fill, int shadow = 1, int border = 1, string name = "Box")
        {
            var root = Node(name, parent);
            if (shadow > 0)
            {
                var sh = Stretch(Img(root, Pal.Ink, null, "Shadow").rectTransform);
                sh.offsetMin = new Vector2(0, -shadow); sh.offsetMax = new Vector2(0, -shadow);
            }
            Stretch(Img(root, Pal.Ink, null, "Border").rectTransform);
            var f = Img(root, fill, null, "Fill");
            Stretch(f.rectTransform, border);
            var content = Stretch(Node("Content", root));
            return content;
        }

        public static Image FillOf(RectTransform boxContent) => boxContent.parent.Find("Fill").GetComponent<Image>();

        public TextMeshProUGUI Text(Transform parent, string s, int size = 8, Color? color = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "Text")
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.fontSize = size;
            t.color = color ?? Pal.Ink;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            t.text = s;
            return t;
        }

        private readonly System.Collections.Generic.Dictionary<(string, int), float> _widths = new();
        private TextMeshProUGUI _probe;

        /// <summary>Metnin tek satırdaki piksel genişliği (önbellekli).</summary>
        public float Width(string s, int size = 8)
        {
            if (_widths.TryGetValue((s, size), out float w)) return w;
            if (_probe == null)
            {
                _probe = Text(null, "", size, null, TextAlignmentOptions.Left, "WidthProbe");
                _probe.gameObject.SetActive(false);
                _probe.textWrappingMode = TextWrappingModes.NoWrap;
            }
            _probe.fontSize = size;
            w = Mathf.Ceil(_probe.GetPreferredValues(s).x);
            _widths[(s, size)] = w;
            return w;
        }

        public Button Button(Transform parent, string label, Action onClick, BtnStyle style = BtnStyle.Mustard, float w = 0, float h = 16)
        {
            if (w <= 0) w = Width(label) + 12;
            var content = Box(parent, style switch { BtnStyle.Alt => Pal.Card, BtnStyle.Pink => Pal.Yarn, _ => Pal.Mus }, 1, 1, "Btn");
            var root = (RectTransform)content.parent;
            root.sizeDelta = new Vector2(w, h);
            var fill = FillOf(content);
            fill.raycastTarget = true;
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            var cb = b.colors;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
            cb.pressedColor = new Color(.85f, .85f, .85f);
            cb.disabledColor = new Color(1, 1, 1, .45f);
            b.colors = cb;
            var t = Text(content, label, 8, style == BtnStyle.Pink ? Pal.White : Pal.Ink);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(t.rectTransform);
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static void SetEnabled(Button b, bool on)
        {
            b.interactable = on;
            if (!b.TryGetComponent<CanvasGroup>(out var g)) g = b.gameObject.AddComponent<CanvasGroup>();
            g.alpha = on ? 1 : .45f;
        }

        public static TextMeshProUGUI Label(Button b) => b.GetComponentInChildren<TextMeshProUGUI>();

        /// <summary>Bantlı karton tabela (referans .sign): kutu rengi, iç açık çizgi, iki bant parçası.</summary>
        public static RectTransform Sign(Transform parent, Vector2 size)
        {
            var content = Box(parent, Pal.BoxHi, 2, 1, "Sign");
            var root = (RectTransform)content.parent;
            Place(root, new Vector2(.5f, .5f), Vector2.zero, size);
            var inner = Stretch(Img(root, Pal.Box, null, "Inner").rectTransform, 2);
            inner.SetSiblingIndex(content.GetSiblingIndex());
            foreach (var (x, rot) in new[] { (-1f, -8f), (1f, 7f) })
            {
                var tape = Img(root, Pal.Tape, null, "Tape").rectTransform;
                Place(tape, new Vector2(.5f + x * .5f, 1), new Vector2(-x * 30, 2), new Vector2(24, 8));
                tape.localRotation = Quaternion.Euler(0, 0, rot);
            }
            content.offsetMin = new Vector2(6, 5); content.offsetMax = new Vector2(-6, -6);
            return content;
        }

        /// <summary>Yatay sıra; çocuklar kendi boyutunu korur.</summary>
        public static RectTransform Row(Transform parent, float spacing = 4, TextAnchor align = TextAnchor.MiddleCenter, string name = "Row")
        {
            var rt = Node(name, parent);
            var l = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            l.spacing = spacing; l.childAlignment = align;
            l.childControlWidth = l.childControlHeight = false;
            l.childForceExpandWidth = l.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Column(Transform parent, float spacing = 4, TextAnchor align = TextAnchor.UpperCenter, string name = "Col")
        {
            var rt = Node(name, parent);
            var l = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            l.spacing = spacing; l.childAlignment = align;
            l.childControlWidth = l.childControlHeight = false;
            l.childForceExpandWidth = l.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Size(Component c, float w, float h)
        {
            var rt = (RectTransform)c.transform;
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Hap şeklinde etiket (referans .chip).</summary>
        public RectTransform Chip(Transform parent, string text, Color fill)
        {
            float w = Width(text) + 8;
            var content = Box(parent, fill, 0, 1, "Chip");
            var root = (RectTransform)content.parent;
            root.sizeDelta = new Vector2(w, 11);
            var t = Text(content, text);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(t.rectTransform);
            return root;
        }
    }
}
