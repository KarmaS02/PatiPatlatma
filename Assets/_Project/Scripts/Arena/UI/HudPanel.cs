using PatiPatlatma.Arena.AI;
using PatiPatlatma.Arena.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>
    /// Sağ panel (referans: header + .room + #hud künyeleri + .note). Künyede can, kalkan, tekme, lanet, yumak,
    /// menzil, hız ve kazanılan turlar görünür. Model değişince <see cref="Refresh"/> ile yeniden kurulur.
    /// </summary>
    public sealed class HudPanel
    {
        private const float Wd = 208;
        private readonly ArenaApp _app;
        private readonly UIFactory _f;
        private readonly RectTransform _room, _tags;
        private readonly TextMeshProUGUI _roomName, _roomDesc, _mute;
        private readonly RectTransform _roomChip;
        private readonly Image _logo;

        public HudPanel(ArenaApp app, UIFactory f, RectTransform canvas)
        {
            _app = app;
            _f = f;
            var side = UIFactory.Place(UIFactory.Node("Side", canvas), new Vector2(0, 1), new Vector2(266, -6), new Vector2(Wd, 258));

            _logo = UIFactory.Img(side, Color.white, CatArt.Frames(0, ArenaApp.SeatColor(0), 1)[0][0], "Logo");
            UIFactory.Place(_logo.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(22, 22));
            var title = f.Text(side, "Pati <color=#e0507f>Arena</color>", 16, Pal.Ink, TextAlignmentOptions.Left);
            UIFactory.Place(title.rectTransform, new Vector2(0, 1), new Vector2(26, -1), new Vector2(150, 16));
            var sub = f.Text(side, "Evin her odası ayrı bir arena", 8, Pal.Mute, TextAlignmentOptions.Left);
            UIFactory.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(26, -16), new Vector2(180, 9));
            var lan = f.Chip(side, "LAN", Pal.Mus);
            UIFactory.Place(lan, new Vector2(0, 1), new Vector2(26 + f.Width("PATİ ARENA", 16) + 4, -2), lan.sizeDelta);

            var rc = UIFactory.Box(side, Pal.Card, 1, 1, "Room");
            _room = (RectTransform)rc.parent;
            UIFactory.Place(_room, new Vector2(0, 1), new Vector2(0, -26), new Vector2(Wd, 36));
            _roomName = f.Text(rc, "", 8, Pal.Ink, TextAlignmentOptions.Left);
            UIFactory.Place(_roomName.rectTransform, new Vector2(0, 1), new Vector2(4, -2), new Vector2(100, 11));
            _roomChip = UIFactory.Node("ChipHolder", rc);
            UIFactory.Place(_roomChip, new Vector2(0, 1), new Vector2(4, -2), new Vector2(80, 11));
            _roomDesc = f.Text(rc, "", 8, Pal.Mute, TextAlignmentOptions.TopLeft);
            UIFactory.Place(_roomDesc.rectTransform, new Vector2(0, 1), new Vector2(4, -12), new Vector2(Wd - 8, 22));

            _tags = UIFactory.Column(side, 3, TextAnchor.UpperLeft, "Tags");
            UIFactory.Place(_tags, new Vector2(0, 1), new Vector2(0, -66), new Vector2(Wd, 140));

            var nc = UIFactory.Box(side, Pal.Card, 1, 1, "Note");
            UIFactory.Place((RectTransform)nc.parent, new Vector2(0, 0), new Vector2(0, 1), new Vector2(Wd, 54));
            var n = f.Text(nc, "Kontroller\n1. oyuncu: WASD + Boşluk\n2. oyuncu: yön tuşları + Enter", 8, Pal.Ink, TextAlignmentOptions.TopLeft);
            UIFactory.Place(n.rectTransform, new Vector2(0, 1), new Vector2(4, -2), new Vector2(Wd - 8, 33));
            var row = UIFactory.Row(nc, 4, TextAnchor.MiddleLeft);
            UIFactory.Place(row, new Vector2(0, 0), new Vector2(4, 2), new Vector2(Wd - 8, 14));
            f.Button(row, "Duraklat (P)", app.TogglePause, BtnStyle.Alt, 0, 13);
            _mute = UIFactory.Label(f.Button(row, "Ses: açık", app.ToggleMute, BtnStyle.Alt, 70, 13));
        }

        public void Tick(float now)
        {
            int f = Mathf.FloorToInt(now / 600) % 4;
            _logo.sprite = CatArt.Frames(0, ArenaApp.SeatColor(0), 1)[0][f == 3 ? 1 : 0];
        }

        public void Refresh()
        {
            _mute.text = _app.Sfx.Muted ? "Ses: kapalı" : "Ses: açık";
            var m = _app.Match;
            bool on = m != null && m.Board != null;
            _room.gameObject.SetActive(on);
            UIFactory.Clear(_tags);
            if (!on) return;

            _roomName.text = m.Arena.Name;
            UIFactory.Clear(_roomChip);
            var chip = _f.Chip(_roomChip, m.Arena.Mech, Pal.Card);
            UIFactory.Place(chip, new Vector2(0, 1), new Vector2(_f.Width(m.Arena.Name) + 4, 0), chip.sizeDelta);
            _roomDesc.text = m.Arena.Desc;
            foreach (var p in m.Players) Tag(p, m);
        }

        private void Tag(Player p, Match m)
        {
            var c = UIFactory.Box(_tags, Pal.Card, 1, 1, "Tag");
            var root = (RectTransform)c.parent;
            root.sizeDelta = new Vector2(Wd, 31);
            if (!p.Alive) root.gameObject.AddComponent<CanvasGroup>().alpha = .55f;

            var strip = UIFactory.Img(c, p.Color, null, "Strip");
            UIFactory.Place(strip.rectTransform, new Vector2(0, .5f), Vector2.zero, new Vector2(4, 29));
            var cat = UIFactory.Img(c, Color.white, CatArt.Frames(p.CatIndex, p.Color, p.AccIndex)[0][0], "Cat");
            cat.preserveAspect = false;
            UIFactory.Place(cat.rectTransform, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(22, 22));

            var name = _f.Text(c, p.Name, 8, Pal.Ink, TextAlignmentOptions.Left);
            UIFactory.Place(name.rectTransform, new Vector2(0, 1), new Vector2(31, -1), new Vector2(90, 10));
            if (p.IsBot)
            {
                var chip = _f.Chip(c, Difficulty.Get(p.Diff).Name, Pal.Diff[Mathf.Clamp(p.Diff, 0, 3)]);
                UIFactory.Place(chip, new Vector2(1, 1), new Vector2(-3, -1), chip.sizeDelta);
            }
            else
            {
                var role = _f.Text(c, _app.RoleOf(p), 8, Pal.Mute, TextAlignmentOptions.Right);
                UIFactory.Place(role.rectTransform, new Vector2(1, 1), new Vector2(-3, -1), new Vector2(80, 10));
            }

            var r1 = UIFactory.Row(c, 1, TextAnchor.MiddleLeft, "Life");
            UIFactory.Place(r1, new Vector2(0, 1), new Vector2(31, -11), new Vector2(Wd - 34, 9));
            for (int i = 0; i < m.Rules.Hp; i++) Icon(r1, i < p.Hp ? "heart" : "heartE");
            if (p.Shield) Icon(r1, "shield");
            if (p.CanKick) Icon(r1, "kick");
            if (p.Curse is { } cu)
            {
                Icon(r1, "curse");
                Num(r1, Curse.Label(cu), H(0x3d4720));
            }

            var r2 = UIFactory.Row(c, 1, TextAnchor.MiddleLeft, "Stats");
            UIFactory.Place(r2, new Vector2(0, 1), new Vector2(31, -20), new Vector2(Wd - 34, 9));
            Icon(r2, "yarn"); Num(r2, p.MaxBombs.ToString());
            Icon(r2, "range"); Num(r2, p.Range.ToString());
            Icon(r2, "fish"); Num(r2, (Mathf.RoundToInt((p.Speed - ArenaConst.BaseSpeed) / ArenaConst.SpeedStep) + 1).ToString());
            for (int i = 0; i < m.Rules.Wins; i++) Icon(r2, i < p.Score ? "paw" : "pawE");
        }

        private static Color32 H(int v) => Pal.H(v);

        private static void Icon(Transform row, string k)
        {
            var s = IconArt.Get(k);
            var img = UIFactory.Img(row, Color.white, s, k);
            img.preserveAspect = false;
            UIFactory.Size(img, s.rect.width, s.rect.height);
        }

        private void Num(Transform row, string s, Color32? col = null)
        {
            var t = _f.Text(row, s, 8, col ?? Pal.Mute, TextAlignmentOptions.Left);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.Size(t, _f.Width(s) + 3, 9);
        }
    }
}
