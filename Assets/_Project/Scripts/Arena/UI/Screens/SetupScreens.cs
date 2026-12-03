using PatiPatlatma.Arena.AI;
using PatiPatlatma.Arena.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>Adım 1/3 — oda seçimi (referans #sArena, buildArenas).</summary>
    public sealed class ArenaSelectScreen : ArenaScreen
    {
        private RectTransform _grid;
        private TextMeshProUGUI _desc;
        private Button _rot;

        protected override Vector2 SignSize => new(440, 236);

        protected override void Build()
        {
            Para("Adım 1 / 3", 10, Pal.H(0x5a3b25));
            Title("Oda seç");
            _grid = UIFactory.Node("Arenas", Content);
            _grid.sizeDelta = new Vector2(W, 140);
            var g = _grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(136, 66);
            g.spacing = new Vector2(6, 6);
            g.childAlignment = TextAnchor.UpperCenter;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            _desc = Para("", 11, Pal.Mute);
            var rr = Row(15);
            _rot = F.Button(rr, "( ) Her tur sıradaki arenaya geç", () => { App.Rotate = !App.Rotate; Refresh(); }, BtnStyle.Alt, 0, 14);
            var r = Row();
            F.Button(r, "Geri", () => App.UI.Show(App.IsHost ? ScreenId.Lobby : ScreenId.Menu), BtnStyle.Alt, 50);
            F.Button(r, "İleri", () => App.UI.Show(ScreenId.Cats), BtnStyle.Mustard, 50);
        }

        public override void Refresh()
        {
            UIFactory.Clear(_grid);
            for (int i = 0; i < ArenaDefs.All.Length; i++) Card(i, ArenaDefs.All[i].Name, ArenaDefs.All[i].Mech, ActorArt.Preview(ArenaDefs.All[i]));
            Card(-1, "Rastgele", "Sürpriz", null);
            _desc.text = App.ArenaSel == -1 ? "Her tur farklı bir oda seçilir." : ArenaDefs.All[App.ArenaSel].Desc;
            UIFactory.Label(_rot).text = (App.Rotate ? "(X) " : "( ) ") + "Her tur sıradaki arenaya geç";
            UIFactory.SetEnabled(_rot, App.ArenaSel != -1);
        }

        private void Card(int idx, string name, string mech, Sprite preview)
        {
            bool on = App.ArenaSel == idx;
            var holder = UIFactory.Node("Card", _grid);
            if (on)
            {
                var ring = UIFactory.Img(holder, Pal.Yarn, null, "On");
                UIFactory.Stretch(ring.rectTransform, -2);
            }
            var c = UIFactory.Box(holder, on ? Pal.On : Pal.Card, 1, 1, "Acard");
            var root = UIFactory.Stretch((RectTransform)c.parent);
            var fill = UIFactory.FillOf(c);
            fill.raycastTarget = true;
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            b.onClick.AddListener(() =>
            {
                App.ArenaSel = idx;
                if (idx == -1) App.Rotate = false;
                App.PlaySound("tick");
                Refresh();
            });

            var pv = UIFactory.Node("Prev", c);
            UIFactory.Place(pv, new Vector2(0, 1), new Vector2(3, -3), new Vector2(47, 41));
            UIFactory.Stretch(UIFactory.Img(pv, Pal.Wood2).rectTransform);
            if (preview != null)
            {
                var img = UIFactory.Img(pv, Color.white, preview);
                img.preserveAspect = false;
                UIFactory.Stretch(img.rectTransform, 1);
            }
            else
            {
                UIFactory.Stretch(UIFactory.Img(pv, Pal.BoxHi).rectTransform, 1);
                var q = F.Text(pv, "?", 24);
                UIFactory.Stretch(q.rectTransform);
            }

            var n = F.Text(c, name, 8, Pal.Ink, TextAlignmentOptions.TopLeft);
            UIFactory.Place(n.rectTransform, new Vector2(0, 1), new Vector2(54, -4), new Vector2(78, 30));
            var chip = F.Chip(c, mech, Pal.Card);
            UIFactory.Place(chip, new Vector2(0, 0), new Vector2(3, 3), chip.sizeDelta);
        }
    }

    /// <summary>Adım 2/3 — kediler ve koltuklar (referans #sCats, buildSeats).</summary>
    public sealed class CatsScreen : ArenaScreen
    {
        private RectTransform _humans, _seats;
        private TextMeshProUGUI _msg;
        private Button _next;
        private readonly Image[] _cats = new Image[4];

        protected override Vector2 SignSize => new(440, 250);

        protected override void Build()
        {
            Para("Adım 2 / 3", 10, Pal.H(0x5a3b25));
            Title("Kediler");
            Para("Kaç kişi oynuyor? Boş koltuklara bot oturur, botun seviyesini seç.");
            _humans = Row(15);
            _seats = Row(148, 6);
            _seats.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            _msg = Para("", 11, Pal.Msg);
            var r = Row();
            F.Button(r, "Geri", () => App.UI.Show(ScreenId.Arena), BtnStyle.Alt, 50);
            _next = F.Button(r, "İleri", () => App.UI.Show(ScreenId.Rules), BtnStyle.Mustard, 50);
        }

        public override void Refresh()
        {
            UIFactory.Clear(_humans);
            foreach (int n in new[] { 1, 2 })
                F.Button(_humans, $"{n} kişi", () => { App.SetHumans(n); App.PlaySound("tick"); Refresh(); },
                    App.Humans == n ? BtnStyle.Pink : BtnStyle.Alt, 50, 14);
            UIFactory.Clear(_seats);
            int act = 0;
            for (int i = 0; i < 4; i++)
            {
                if (App.Seats[i].Type != SeatType.Off) act++;
                SeatCol(i);
            }
            _msg.text = act < 2 ? "Maç için en az 2 kedi lazım." : "";
            UIFactory.SetEnabled(_next, act >= 2);
        }

        private void SeatCol(int i)
        {
            var s = App.Seats[i];
            const float w = 98;
            var col = UIFactory.Column(_seats, 2);
            col.sizeDelta = new Vector2(w, 148);
            if (s.Type == SeatType.Off) col.gameObject.AddComponent<CanvasGroup>().alpha = .5f;

            var top = UIFactory.Node("Top", col);
            top.sizeDelta = new Vector2(w, 66);
            var cushion = UIFactory.Box(top, ArenaApp.SeatColor(i), 0, 1, "Cushion");
            UIFactory.Place((RectTransform)cushion.parent, new Vector2(.5f, 0), Vector2.zero, new Vector2(w, 24));
            var name = F.Text(cushion, $"{CatArt.Cats[s.Cat].Name}\n<color=#fff4dd>{CatArt.AccName(s.Acc)}</color>", 8, Pal.White);
            UIFactory.Stretch(name.rectTransform);
            _cats[i] = CatImage(top, null, 44);
            UIFactory.Place(_cats[i].rectTransform, new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(44, 44));

            Pair(col, w, "kedi", d => s.Cat = (s.Cat + d + CatArt.Cats.Length) % CatArt.Cats.Length, s.Type == SeatType.Net);
            Pair(col, w, "süs", d => s.Acc = (s.Acc + d + CatArt.AccCount) % CatArt.AccCount, s.Type == SeatType.Net);

            if (s.Type is SeatType.P1 or SeatType.P2 or SeatType.Net)
            {
                var who = UIFactory.Box(col, Pal.Yarn, 0, 1, "Who");
                ((RectTransform)who.parent).sizeDelta = new Vector2(w, 16);
                string label = s.Type == SeatType.P1 ? "1. oyuncu - WASD" : s.Type == SeatType.P2 ? "2. oyuncu - oklar" : "LAN misafiri";
                UIFactory.Stretch(F.Text(who, label, 8, Pal.White).rectTransform);
            }
            else
                F.Button(col, s.Type == SeatType.Off ? "Kapalı <>" : "Bot <>", () =>
                {
                    s.Type = s.Type == SeatType.Bot ? SeatType.Off : SeatType.Bot;
                    App.PlaySound("tick");
                    Refresh();
                    App.Net.BroadcastLobby();
                }, BtnStyle.Alt, w, 15);

            if (s.Type == SeatType.Bot)
            {
                string bars = new string('+', s.Diff + 1) + new string('-', 3 - s.Diff);
                var b = F.Button(col, $"{Difficulty.Get(s.Diff).Name} {bars}", () =>
                {
                    s.Diff = (s.Diff + 1) % 4;
                    App.PlaySound("tick");
                    Refresh();
                    App.Net.BroadcastLobby();
                }, BtnStyle.Alt, w, 15);
                UIFactory.FillOf((RectTransform)b.transform.Find("Content")).color = Pal.Diff[s.Diff];
            }
        }

        private void Pair(Transform col, float w, string label, System.Action<int> change, bool locked)
        {
            var row = UIFactory.Node("Pair", col);
            row.sizeDelta = new Vector2(w, 14);
            void Btn(string t, int d, float ax)
            {
                var b = F.Button(row, t, () =>
                {
                    if (locked) return;
                    change(d);
                    App.PlaySound("tick");
                    Refresh();
                    App.Net.BroadcastLobby();
                }, BtnStyle.Alt, 16, 13);
                UIFactory.Place((RectTransform)b.transform, new Vector2(ax, .5f), Vector2.zero, new Vector2(16, 13));
            }
            Btn("<", -1, 0);
            var t = F.Text(row, label, 8, Pal.Text2);
            UIFactory.Stretch(t.rectTransform);
            Btn(">", 1, 1);
        }

        public override void Tick(float now)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_cats[i] == null) continue;
                var s = App.Seats[i];
                int dir = new[] { (int)Facing.Down, (int)Facing.Right, (int)Facing.Up, (int)Facing.Left }[Mathf.FloorToInt(now / 1600 + i) % 4];
                _cats[i].sprite = CatArt.Frames(s.Cat, ArenaApp.SeatColor(i), s.Acc)[dir][Mathf.FloorToInt(now / 150 + i) % 4];
            }
        }
    }

    /// <summary>Adım 3/3 — ev kuralları (referans #sRules, RULE_UI).</summary>
    public sealed class RulesScreen : ArenaScreen
    {
        private RectTransform _rules;

        protected override Vector2 SignSize => new(380, 196);

        protected override void Build()
        {
            Para("Adım 3 / 3", 10, Pal.H(0x5a3b25));
            Title("Ev kuralları");
            _rules = UIFactory.Column(Content, 3);
            _rules.sizeDelta = new Vector2(W, 112);
            Gap(2);
            var r = Row();
            F.Button(r, "Geri", () => App.UI.Show(ScreenId.Cats), BtnStyle.Alt, 50);
            F.Button(r, "Maçı başlat", App.StartMatch, BtnStyle.Pink);
        }

        public override void Refresh()
        {
            UIFactory.Clear(_rules);
            var R = App.Rules;
            Rule("Maçı kazanmak için", new[] { "1 tur", "3 tur", "5 tur" }, new[] { 1, 3, 5 }, R.Wins, v => R.Wins = v);
            Rule("Başlangıç canı", new[] { "1", "2", "3" }, new[] { 1, 2, 3 }, R.Hp, v => R.Hp = v);
            Rule("Ani ölüme kadar", new[] { "60 sn", "90 sn", "120 sn" }, new[] { 60, 90, 120 }, R.Time, v => R.Time = v);
            Rule("Güçlendirme", new[] { "Az", "Normal", "Bol" }, new[] { 20, 35, 55 }, Mathf.RoundToInt(R.Drops * 100), v => R.Drops = v / 100f);
            Rule("Lanetli tüy yumağı", new[] { "Açık", "Kapalı" }, new[] { 1, 0 }, R.Curse ? 1 : 0, v => R.Curse = v == 1);
        }

        private void Rule(string label, string[] names, int[] values, int cur, System.Action<int> set)
        {
            var c = UIFactory.Box(_rules, Pal.H(0xdfa767), 0, 1, "Rule");
            UIFactory.FillOf(c).transform.parent.Find("Border").GetComponent<Image>().color = Pal.H(0xb17840);
            ((RectTransform)c.parent).sizeDelta = new Vector2(W, 20);
            var t = F.Text(c, label, 8, Pal.Ink, TextAlignmentOptions.Left);
            UIFactory.Place(t.rectTransform, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(150, 11));
            var seg = UIFactory.Row(c, 3, TextAnchor.MiddleRight);
            UIFactory.Place(seg, new Vector2(1, .5f), new Vector2(-4, 0), new Vector2(200, 16));
            for (int i = 0; i < names.Length; i++)
            {
                int v = values[i];
                F.Button(seg, names[i], () => { set(v); App.PlaySound("tick"); Refresh(); },
                    cur == v ? BtnStyle.Mustard : BtnStyle.Alt, 0, 14);
            }
        }
    }
}
