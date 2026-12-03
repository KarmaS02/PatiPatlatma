using System.Collections.Generic;
using PatiPatlatma.Arena.AI;
using PatiPatlatma.Arena.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>Tur/maç sonucu. Ev sahibi kendi maçından kurar, misafire "over" iletisiyle aynen gider.</summary>
    public sealed class OverInfo
    {
        public bool IsMatch;
        public int WinnerId = -1;
        public string Title = "", Next = "";
        /// <summary>Tur: ad, renk, skor, hedef. Maç: ad, renk, seviye, tur, eleme, kutu, güçlendirme.</summary>
        public readonly List<string[]> Rows = new();

        public static OverInfo Build(Match m)
        {
            var o = new OverInfo { IsMatch = m.Champion != null, WinnerId = m.Winner?.Id ?? -1 };
            string Hex(Player p) => ColorUtility.ToHtmlStringRGB(p.Color);
            if (o.IsMatch)
            {
                o.Title = $"{m.Champion.Name} evin şampiyonu!";
                var rows = new List<Player>(m.Players);
                rows.Sort((a, b) => b.Score != a.Score ? b.Score - a.Score : b.Stats.Kills - a.Stats.Kills);
                foreach (var p in rows)
                    o.Rows.Add(new[] { p.Name, Hex(p), p.IsBot ? Difficulty.Get(p.Diff).Name : "", p.Score.ToString(),
                        p.Stats.Kills.ToString(), p.Stats.Boxes.ToString(), p.Stats.Picks.ToString() });
            }
            else
            {
                o.Title = m.Winner != null ? $"{m.Winner.Name} turu aldı" : "Berabere!";
                var nx = m.NextArenaPreview();
                o.Next = "Sıradaki: " + (nx == null ? "rastgele oda" : nx.Name);
                foreach (var p in m.Players) o.Rows.Add(new[] { p.Name, Hex(p), p.Score.ToString(), m.Rules.Wins.ToString() });
            }
            return o;
        }
    }

    /// <summary>Ortak sonuç tabelası: kazanan kedi, başlık, içerik, ev sahibine düğmeler / misafire bekleme notu.</summary>
    public abstract class ResultScreen : ArenaScreen
    {
        protected override bool OverBoard => true;
        private Image _cat;
        private TextMeshProUGUI _title, _guest;
        protected RectTransform Body;
        private RectTransform _buttons;
        public OverInfo Info;

        protected abstract string PrimaryLabel { get; }
        protected abstract void Primary();
        protected abstract void Fill(OverInfo o);
        protected abstract float BodyHeight { get; }

        protected override void Build()
        {
            var top = Row(30);
            _cat = CatImage(top, null, 30);
            _title = Title("", null, W);
            Body = UIFactory.Column(Content, 2);
            Body.sizeDelta = new Vector2(W, BodyHeight);
            _buttons = Row();
            F.Button(_buttons, PrimaryLabel, Primary, BtnStyle.Pink);
            F.Button(_buttons, "Menü", App.BackToMenu, BtnStyle.Alt, 40);
            _guest = Para(this is MatchScreen ? "Ev sahibi rövanşa karar verecek." : "Ev sahibi sonraki turu başlatacak.", 11, Pal.H(0x5a3b25));
        }

        public override void Refresh()
        {
            var o = App.IsGuest ? Info : App.Match != null ? OverInfo.Build(App.Match) : null;
            if (o == null) return;
            _title.text = o.Title;
            _title.transform.parent.GetChild(0).GetComponent<TextMeshProUGUI>().text = o.Title;
            _title.fontSize = _title.transform.parent.GetChild(0).GetComponent<TextMeshProUGUI>().fontSize = F.Width(o.Title, 16) > W ? 8 : 16;
            UIFactory.Clear(Body);
            Fill(o);
            _buttons.gameObject.SetActive(!App.IsGuest);
            _guest.gameObject.SetActive(App.IsGuest);
        }

        public override void Tick(float now)
        {
            var w = App.Match?.Players.Find(p => App.Match.Winner == p || (App.IsGuest && Info != null && p.Id == Info.WinnerId));
            _cat.enabled = w != null;
            if (w != null) _cat.sprite = CatArt.Frames(w.CatIndex, w.Color, w.AccIndex)[0][Mathf.FloorToInt(now / 140) % 4];
        }

        protected static Color32 Col(string hex) => PixelGrid.Hex(hex);
    }

    public sealed class RoundScreen : ResultScreen
    {
        protected override Vector2 SignSize => new(228, 158);
        protected override string PrimaryLabel => "Sonraki tur";
        protected override float BodyHeight => 64;
        protected override void Primary() => App.NextRound();

        protected override void Fill(OverInfo o)
        {
            foreach (var r in o.Rows)
            {
                var row = UIFactory.Row(Body, 1);
                row.sizeDelta = new Vector2(W, 11);
                var sw = UIFactory.Img(row, Col(r[1]));
                UIFactory.Size(sw, 6, 6);
                var t = F.Text(row, " " + r[0] + " ", 8, Pal.Ink, TextAlignmentOptions.Left);
                UIFactory.Size(t, F.Width(" " + r[0] + " ") + 2, 11);
                int score = int.Parse(r[2]), wins = int.Parse(r[3]);
                for (int i = 0; i < wins; i++)
                {
                    var s = IconArt.Get(i < score ? "paw" : "pawE");
                    UIFactory.Size(UIFactory.Img(row, Color.white, s), 7, 7);
                }
            }
            var n = F.Text(Body, o.Next, 8, Pal.H(0x5a3b25));
            UIFactory.Size(n, W, 11);
        }
    }

    public sealed class MatchScreen : ResultScreen
    {
        protected override Vector2 SignSize => new(232, 178);
        protected override string PrimaryLabel => "Rövanş";
        protected override float BodyHeight => 66;
        protected override void Primary() => App.Rematch();

        private static readonly float[] Cols = { 74, 26, 30, 26, 46 };

        protected override void Fill(OverInfo o)
        {
            var table = UIFactory.Box(Body, Pal.Card, 0, 1, "Table");
            ((RectTransform)table.parent).sizeDelta = new Vector2(W, 13 + 12 * o.Rows.Count);
            var col = UIFactory.Stretch(UIFactory.Column(table, 1, TextAnchor.UpperLeft), 1);
            Line(col, new[] { "Kedi", "Tur", "Eleme", "Kutu", "Güç" }, Pal.H(0xf1dcab), null);
            foreach (var r in o.Rows) Line(col, new[] { r[0], r[3], r[4], r[5], r[6] }, Pal.Card, r[1]);
        }

        private void Line(Transform parent, string[] cells, Color32 bg, string color)
        {
            var row = UIFactory.Node("Line", parent);
            row.sizeDelta = new Vector2(W - 2, 11);
            UIFactory.Stretch(UIFactory.Img(row, bg).rectTransform);
            float x = 3;
            for (int i = 0; i < cells.Length; i++)
            {
                if (i == 0 && color != null)
                {
                    var sw = UIFactory.Img(row, Col(color));
                    UIFactory.Place(sw.rectTransform, new Vector2(0, .5f), new Vector2(x, 0), new Vector2(6, 6));
                }
                var t = F.Text(row, cells[i], 8, Pal.Ink, i == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
                float ox = i == 0 && color != null ? 9 : 0;
                UIFactory.Place(t.rectTransform, new Vector2(0, .5f), new Vector2(x + ox, 0), new Vector2(Cols[i] - ox, 11));
                x += Cols[i];
            }
        }
    }

    /// <summary>Mola (referans #sPause).</summary>
    public sealed class PauseScreen : ArenaScreen
    {
        protected override bool OverBoard => true;
        protected override Vector2 SignSize => new(210, 84);
        private RectTransform _buttons;
        private TextMeshProUGUI _guest;

        protected override void Build()
        {
            Title("Mola");
            Para("Kediler mama yiyor. Hazır olunca devam.", 20);
            _buttons = Row();
            F.Button(_buttons, "Devam", App.TogglePause, BtnStyle.Pink, 50);
            F.Button(_buttons, "Menüye dön", App.BackToMenu, BtnStyle.Alt);
            _guest = Para("Ev sahibi oyunu duraklattı.", 11, Pal.H(0x5a3b25));
        }

        public override void Refresh()
        {
            _buttons.gameObject.SetActive(!App.IsGuest);
            _guest.gameObject.SetActive(App.IsGuest);
        }
    }
}
