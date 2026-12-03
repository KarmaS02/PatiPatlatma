using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    public enum ScreenId { None, Menu, Arena, Cats, Rules, Help, Round, Match, Pause, Lan, Lobby, Wait }

    /// <summary>
    /// Ekran temeli (referans: .scr + .sign). Karartılmış arka plan üstünde bantlı karton tabela; içerik dikey
    /// sıralanır. Menü ekranları tüm pencereyi, tur/maç/mola ekranları yalnızca oyun alanını kaplar.
    /// </summary>
    public abstract class ArenaScreen
    {
        /// <summary>Oyun alanının tuvaldeki yeri (sol alt köken, piksel).</summary>
        public static readonly Rect BoardRect = new(16, 31, 240, 208);

        protected ArenaApp App;
        protected UIFactory F;
        protected RectTransform Content;
        public RectTransform Root { get; private set; }

        protected virtual bool OverBoard => false;
        protected abstract Vector2 SignSize { get; }
        protected float W => SignSize.x - 12;

        public void Create(ArenaApp app, UIFactory f, RectTransform canvas)
        {
            App = app;
            F = f;
            Root = UIFactory.Node(GetType().Name, canvas);
            if (OverBoard) UIFactory.Place(Root, Vector2.zero, BoardRect.position, BoardRect.size);
            else UIFactory.Stretch(Root);
            var dim = UIFactory.Img(Root, new Color32(0x3a, 0x25, 0x16, 0xa6), null, "Dim");
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var body = UIFactory.Sign(Root, SignSize);
            Content = UIFactory.Stretch(UIFactory.Column(body, 3));
            Build();
            Root.gameObject.SetActive(false);
        }

        protected abstract void Build();
        public virtual void Refresh() { }
        public virtual void Tick(float now) { }

        protected TextMeshProUGUI Title(string s, Transform parent = null, float w = 0)
        {
            var box = UIFactory.Node("Title", parent ?? Content);
            box.sizeDelta = new Vector2(w > 0 ? w : W, 18);
            var sh = F.Text(box, s, 16, Pal.BoxHi);
            UIFactory.Stretch(sh.rectTransform);
            sh.rectTransform.anchoredPosition = new Vector2(1, -1);
            var t = F.Text(box, s, 16);
            UIFactory.Stretch(t.rectTransform);
            return t;
        }

        protected TextMeshProUGUI Para(string s, float h = 11, Color? color = null, Transform parent = null, float w = 0)
        {
            var t = F.Text(parent ?? Content, s, 8, color ?? Pal.Text2);
            UIFactory.Size(t, w > 0 ? w : W, h);
            return t;
        }

        protected RectTransform Row(float h = 16, float spacing = 4, Transform parent = null, float w = 0)
        {
            var r = UIFactory.Row(parent ?? Content, spacing);
            r.sizeDelta = new Vector2(w > 0 ? w : W, h);
            return r;
        }

        protected RectTransform Gap(float h)
        {
            var g = UIFactory.Node("Gap", Content);
            g.sizeDelta = new Vector2(W, h);
            return g;
        }

        protected Image CatImage(Transform parent, Sprite s, float size)
        {
            var img = UIFactory.Img(parent, Color.white, s, "Cat");
            img.preserveAspect = false;
            UIFactory.Size(img, size, size);
            return img;
        }

        /// <summary>Lobi satırı (referans .lrow): renk şeridi, kedi, ad, rolü.</summary>
        protected void LobbyRow(Transform parent, int seat, int cat, int acc, string who, bool off, float w)
        {
            var c = UIFactory.Box(parent, Pal.Card, 0, 1, "LRow");
            var root = (RectTransform)c.parent;
            root.sizeDelta = new Vector2(w, 24);
            if (off) root.gameObject.AddComponent<CanvasGroup>().alpha = .5f;
            var strip = UIFactory.Img(c, ArenaApp.SeatColor(seat), null, "Strip");
            UIFactory.Place(strip.rectTransform, new Vector2(0, .5f), Vector2.zero, new Vector2(4, 22));
            var img = CatImage(c, Art.CatArt.Frames(cat, ArenaApp.SeatColor(seat), acc)[0][0], 22);
            UIFactory.Place(img.rectTransform, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(22, 22));
            var n = F.Text(c, Art.CatArt.Cats[cat].Name, 8, Pal.Ink, TextAlignmentOptions.Left);
            UIFactory.Place(n.rectTransform, new Vector2(0, .5f), new Vector2(31, 0), new Vector2(w * .4f, 11));
            var r = F.Text(c, who, 8, Pal.Mute, TextAlignmentOptions.Right);
            UIFactory.Place(r.rectTransform, new Vector2(1, .5f), new Vector2(-4, 0), new Vector2(w * .55f - 10, 11));
        }
    }
}
