using System.Text;
using PatiPatlatma.Arena.Art;
using PatiPatlatma.Arena.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>LAN girişi (referans #sLan): oda kur ya da "Aynı ağ" listesinden / adresle katıl.</summary>
    public sealed class LanScreen : ArenaScreen
    {
        private TextMeshProUGUI _msg;
        private RectTransform _rooms;
        private TMP_InputField _ip;
        private string _roomsSig = "?";
        private float _nextScan;

        protected override Vector2 SignSize => new(400, 226);

        protected override void Build()
        {
            Title("LAN oyunu");
            Para("Bir bilgisayar Oda kur der. Diğerleri aynı ağdaki odayı listeden seçer ya da ev sahibinin adresini yazar.", 22);
            _msg = Para("", 11, Pal.Msg);
            var cols = Row(130, 6);
            cols.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            float cw = (W - 6) / 2;

            var host = Card(cols, cw, "Ev sahibi ol");
            var t = F.Text(host, "Oyunu bu bilgisayar yönetir. Misafirler boş koltuklara oturur, kalan koltuklarda botlar oynar.", 8, Pal.Mute, TextAlignmentOptions.TopLeft);
            UIFactory.Size(t, cw - 8, 44);
            var hr = UIFactory.Row(host, 0);
            hr.sizeDelta = new Vector2(cw - 8, 22);
            F.Button(hr, "Oda kur", () => App.Net.Host(), BtnStyle.Pink, 90, 20);

            var join = Card(cols, cw, "Aynı ağ");
            _rooms = UIFactory.Column(join, 2, TextAnchor.UpperLeft);
            _rooms.sizeDelta = new Vector2(cw - 8, 66);
            var ir = UIFactory.Row(join, 3, TextAnchor.MiddleLeft);
            ir.sizeDelta = new Vector2(cw - 8, 16);
            var lbl = F.Text(ir, "Adres:", 8, Pal.Ink, TextAlignmentOptions.Left);
            UIFactory.Size(lbl, F.Width("Adres:") + 2, 11);
            _ip = Input(ir, 100);
            F.Button(ir, "Katıl", () => App.Net.Join(_ip.text), BtnStyle.Mustard, 0, 15);

            var r = Row();
            F.Button(r, "Geri", () => { App.Net.Discovery.StopListening(); App.UI.Show(ScreenId.Menu); }, BtnStyle.Alt, 50);
        }

        private RectTransform Card(Transform parent, float w, string title)
        {
            var c = UIFactory.Box(parent, Pal.Card, 0, 1, "Card");
            ((RectTransform)c.parent).sizeDelta = new Vector2(w, 130);
            var col = UIFactory.Stretch(UIFactory.Column(c, 3, TextAnchor.UpperLeft), 4);
            var t = F.Text(col, title, 8, Pal.Ink, TextAlignmentOptions.TopLeft);
            UIFactory.Size(t, w - 8, 11);
            return col;
        }

        private TMP_InputField Input(Transform parent, float w)
        {
            var c = UIFactory.Box(parent, Pal.White, 0, 1, "Ip");
            var root = (RectTransform)c.parent;
            root.sizeDelta = new Vector2(w, 15);
            root.gameObject.SetActive(false);
            var area = UIFactory.Stretch(UIFactory.Node("Area", c), 2);
            area.gameObject.AddComponent<RectMask2D>();
            var text = F.Text(area, "", 8, Pal.Ink, TextAlignmentOptions.Left);
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.Stretch(text.rectTransform);
            var ph = F.Text(area, "192.168.1.20", 8, new Color32(0x7a, 0x5a, 0x40, 0x90), TextAlignmentOptions.Left);
            UIFactory.Stretch(ph.rectTransform);
            var input = root.gameObject.AddComponent<TMP_InputField>();
            var fill = UIFactory.FillOf(c);
            fill.raycastTarget = true;
            input.targetGraphic = fill;
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = ph;
            input.fontAsset = F.Font;
            input.pointSize = 8;
            input.characterLimit = 40;
            input.caretColor = Pal.Ink;
            input.customCaretColor = true;
            root.gameObject.SetActive(true);
            return input;
        }

        public override void Refresh()
        {
            App.Net.Discovery.StartListening();
            _msg.text = App.Net.Connecting ? "Bağlanılıyor..." : App.Net.Message;
            _roomsSig = "?";
            _nextScan = 0;
        }

        public override void Tick(float now)
        {
            if (App.Net.Connecting) _msg.text = "Bağlanılıyor...";
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + .5f;
            var rooms = App.Net.Discovery.Rooms();
            var sig = new StringBuilder();
            foreach (var r in rooms) sig.Append(r.Ip).Append(r.Name).Append(r.Port);
            if (sig.ToString() == _roomsSig) return;
            _roomsSig = sig.ToString();
            UIFactory.Clear(_rooms);
            float w = _rooms.sizeDelta.x;
            if (rooms.Count == 0)
            {
                var t = F.Text(_rooms, "Oda aranıyor...", 8, Pal.Mute, TextAlignmentOptions.TopLeft);
                UIFactory.Size(t, w, 11);
            }
            for (int i = 0; i < rooms.Count && i < 4; i++)
            {
                var room = rooms[i];
                string addr = room.Port == NetHost.Port ? room.Ip : room.Ip + ":" + room.Port;
                F.Button(_rooms, $"{room.Name} - {addr}", () => App.Net.Join(addr), BtnStyle.Alt, w, 15);
            }
        }
    }

    /// <summary>Ev sahibi lobisi (referans #sLobby).</summary>
    public sealed class LobbyScreen : ArenaScreen
    {
        private RectTransform _addr, _list;

        protected override Vector2 SignSize => new(400, 214);

        protected override void Build()
        {
            Title("Oda açık");
            Para("Arkadaşların aynı ağda LAN > Aynı ağ listesinde odanı görür ya da bu adresi yazar:", 22);
            _addr = Row(14);
            _list = UIFactory.Node("List", Content);
            _list.sizeDelta = new Vector2(W, 54);
            var g = _list.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2((W - 6) / 2, 24);
            g.spacing = new Vector2(6, 4);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            Para("Misafirler boş koltuklara oturur. Kalan koltuklarda botlar oynar.", 11, Pal.H(0x5a3b25));
            var r = Row();
            F.Button(r, "Maçı ayarla", () => App.UI.Show(ScreenId.Arena), BtnStyle.Pink);
            F.Button(r, "Odayı kapat", () => App.Net.Close(), BtnStyle.Alt);
        }

        public override void Refresh()
        {
            UIFactory.Clear(_addr);
            var ips = App.Net.Ips.Count > 0 ? App.Net.Ips : new System.Collections.Generic.List<string> { "bu bilgisayarın ip adresi" };
            for (int i = 0; i < ips.Count && i < 3; i++) F.Chip(_addr, ips[i], Pal.Card);
            UIFactory.Clear(_list);
            float w = (W - 6) / 2;
            foreach (var s in App.Net.LobbyList())
                LobbyRow(_list, s.i, s.cat, s.acc, App.WhoOf(App.Seats[s.i].Type, s.diff, false), s.type == "off", w);
        }
    }

    /// <summary>Misafir bekleme odası (referans #sWait).</summary>
    public sealed class WaitScreen : ArenaScreen
    {
        private static readonly Color32 Purple = PixelGrid.Hex("#9b6bd6");
        private Image _cat;
        private TextMeshProUGUI _name;
        private RectTransform _list;

        protected override Vector2 SignSize => new(400, 226);

        protected override void Build()
        {
            Title("Odadasın");
            Para("Ev sahibi maçı başlatınca oyun açılacak. Bu arada kedini ve süsünü seçebilirsin.", 22);
            var row = Row(46, 8);
            _cat = CatImage(row, null, 44);
            var col = UIFactory.Column(row, 2, TextAnchor.UpperLeft);
            col.sizeDelta = new Vector2(110, 44);
            Pair(col, "kedi", d => App.Net.MyCat = (App.Net.MyCat + d + CatArt.Cats.Length) % CatArt.Cats.Length);
            Pair(col, "süs", d => App.Net.MyAcc = (App.Net.MyAcc + d + CatArt.AccCount) % CatArt.AccCount);
            _name = F.Text(col, "", 8, Pal.H(0x5a3b25), TextAlignmentOptions.Left);
            UIFactory.Size(_name, 140, 11);
            _list = UIFactory.Node("List", Content);
            _list.sizeDelta = new Vector2(W, 54);
            var g = _list.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2((W - 6) / 2, 24);
            g.spacing = new Vector2(6, 4);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            Para("WASD ya da yön tuşlarıyla yürü, Boşluk ya da Enter ile yumak bırak.", 11, Pal.H(0x5a3b25));
            var r = Row();
            F.Button(r, "Odadan ayrıl", () => App.Net.Close(), BtnStyle.Alt);
        }

        private void Pair(Transform col, string label, System.Action<int> change)
        {
            var row = UIFactory.Row(col, 4, TextAnchor.MiddleLeft);
            row.sizeDelta = new Vector2(110, 14);
            void Btn(string t, int d) => F.Button(row, t, () =>
            {
                change(d);
                App.Net.SendJoin();
                App.PlaySound("tick");
                Refresh();
            }, BtnStyle.Alt, 16, 13);
            Btn("<", -1);
            var tx = F.Text(row, label, 8, Pal.Text2);
            UIFactory.Size(tx, 30, 11);
            Btn(">", 1);
        }

        public override void Refresh()
        {
            _name.text = $"{CatArt.Cats[App.Net.MyCat].Name} - {CatArt.AccName(App.Net.MyAcc)}";
            UIFactory.Clear(_list);
            float w = (W - 6) / 2;
            foreach (var s in App.Net.GuestLobby)
            {
                if (!System.Enum.TryParse<SeatType>(s.type, true, out var t)) t = SeatType.Off;
                LobbyRow(_list, s.i, Mathf.Clamp(s.cat, 0, CatArt.Cats.Length - 1), Mathf.Clamp(s.acc, 0, CatArt.AccCount - 1),
                    App.WhoOf(t, s.diff, t == SeatType.Net && s.net == App.Net.MyId), t == SeatType.Off, w);
            }
        }

        public override void Tick(float now)
        {
            _cat.sprite = CatArt.Frames(App.Net.MyCat, Purple, App.Net.MyAcc)[0][Mathf.FloorToInt(now / 150) % 4];
        }
    }
}
