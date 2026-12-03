using System.Collections.Generic;
using PatiPatlatma.Arena.AI;
using PatiPatlatma.Arena.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>Ana menü (referans #sMenu): başlık, kilim üstünde yürüyen 12 kedi, oyun modları.</summary>
    public sealed class MenuScreen : ArenaScreen
    {
        private const int RugW = 240;
        private readonly List<Image> _rugCats = new();

        protected override Vector2 SignSize => new(320, 196);

        protected override void Build()
        {
            Gap(2);
            Title("PATİ ARENA");
            Para("1-4 kişi (LAN dahil), 12 kedi, 5 oda, 4 bot seviyesi. Yumağını bırak, evin son kedisi sen ol.", 22);
            BuildRug();

            var r1 = Row();
            F.Button(r1, "Oyna", () => Go(ScreenId.Arena), BtnStyle.Pink, 60);
            F.Button(r1, "LAN", () => Go(ScreenId.Lan), BtnStyle.Pink, 44);
            F.Button(r1, "Nasıl oynanır", () => Go(ScreenId.Help), BtnStyle.Alt);
            var r2 = Row();
            F.Button(r2, "Hızlı maç - 1 kişi", () => App.QuickMatch(1));
            F.Button(r2, "Hızlı maç - 2 kişi", () => App.QuickMatch(2));
            var r3 = Row();
            F.Button(r3, "Hikaye modu", OpenStory, BtnStyle.Alt);
            F.Button(r3, "Çıkış", Quit, BtnStyle.Alt);
            Para("WASD+Boşluk - yön tuşları+Enter - P duraklat - M ses", 11, Pal.Text2);
        }

        private void Go(ScreenId id)
        {
            App.PlaySound("tick");
            App.UI.Show(id);
        }

        private void BuildRug()
        {
            var rug = UIFactory.Node("Rug", Content);
            rug.sizeDelta = new Vector2(RugW, 36);
            var mask = rug.gameObject.AddComponent<RectMask2D>();
            _ = mask;
            void R(int x, int y, int w, int h, Color32 c)
            {
                var img = UIFactory.Img(rug, c);
                UIFactory.Place(img.rectTransform, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            }

            R(4, 22, RugW - 8, 12, Pal.H(0xa8323e));
            R(6, 24, RugW - 12, 8, Pal.H(0xd9534f));
            for (int x = 10; x < RugW - 10; x += 12) R(x, 27, 4, 2, Pal.Mus);
            for (int x = 4; x < RugW - 4; x += 4) { R(x, 34, 2, 2, Pal.H(0xf1dcab)); R(x, 20, 2, 2, Pal.H(0xf1dcab)); }
            for (int i = 0; i < CatArt.Cats.Length; i++)
            {
                var img = CatImage(rug, null, 22);
                UIFactory.Place(img.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(22, 22));
                _rugCats.Add(img);
            }
        }

        public override void Tick(float now)
        {
            for (int i = 0; i < _rugCats.Count; i++)
            {
                float t = now / 1000 * 20 + i * 31;
                int x = Mathf.RoundToInt(t % (RugW + 60)) - 30;
                int f = Mathf.FloorToInt(now / 140 + i) % 4;
                _rugCats[i].sprite = CatArt.Frames(i, ArenaApp.SeatColor(i % 4), i % 6)[(int)Facing.Right][f];
                _rugCats[i].rectTransform.anchoredPosition = new Vector2(x, -12);
            }
        }

        private void OpenStory()
        {
            App.PlaySound("tick");
            StoryBridge.OpenStory();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>Nasıl oynanır (referans #sHelp): güçlendirmeler, odalar, bot seviyeleri.</summary>
    public sealed class HelpScreen : ArenaScreen
    {
        protected override Vector2 SignSize => new(456, 250);

        private static readonly (string icon, string name, string desc)[] Pu =
        {
            ("yarn", "Yumak", "Aynı anda bir yumak daha"),
            ("range", "Menzil", "Patlama bir kare uzar"),
            ("fish", "Balık", "Daha hızlı koşarsın"),
            ("heart", "Kalp", "Bir can geri gelir"),
            ("shield", "Kalkan", "Bir vuruşu emer, birikmez"),
            ("kick", "Tekme", "Yumağa yürüyünce onu ittirirsin"),
            ("curse", "Tüy yumağı", "8 sn rastgele lanet: ters yön, uyuşukluk, yumak yok ya da hapşırık"),
        };

        protected override void Build()
        {
            Title("Nasıl oynanır");
            Para("Yumak bırak, kutuları dağıt, rakipleri patlamaya yakala. Son ayakta kalan turu alır.");
            var cols = Row(176, 6);
            cols.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            float cw = (W - 6) / 2;

            var left = Section(cols, cw, "Güçlendirmeler");
            foreach (var (icon, name, desc) in Pu)
            {
                var row = UIFactory.Node("Pu", left);
                row.sizeDelta = new Vector2(cw - 8, icon == "curse" ? 29 : 20);
                var s = IconArt.Get(icon);
                var img = UIFactory.Img(row, Color.white, s);
                UIFactory.Place(img.rectTransform, new Vector2(0, 1), new Vector2(0, -1), new Vector2(s.rect.width, s.rect.height));
                var t = F.Text(row, $"{name}\n<color=#7a5a40>{desc}</color>", 8, Pal.Ink, TextAlignmentOptions.TopLeft);
                UIFactory.Place(t.rectTransform, new Vector2(0, 1), new Vector2(12, 0), new Vector2(cw - 20, row.sizeDelta.y));
            }

            var right = Section(cols, cw, "Odalar");
            foreach (var a in ArenaDefs.All)
            {
                var t = F.Text(right, $"{a.Name} <color=#7a5a40>- {a.Mech}</color>", 8, Pal.Ink, TextAlignmentOptions.TopLeft);
                UIFactory.Size(t, cw - 8, 10);
            }
            var h = F.Text(right, "Bot seviyeleri", 8, Pal.Ink, TextAlignmentOptions.TopLeft);
            UIFactory.Size(h, cw - 8, 12);
            var chips = UIFactory.Row(right, 3, TextAnchor.MiddleLeft);
            chips.sizeDelta = new Vector2(cw - 8, 12);
            for (int i = 0; i < Difficulty.All.Length; i++) F.Chip(chips, Difficulty.All[i].Name, Pal.Diff[i]);
            var note = F.Text(right, "Kolay botlar geç fark eder ve hata yapar. Usta botlar zincir patlamaları hesaplar, tuzak kurar ve yumak tekmeler.", 8, Pal.Mute, TextAlignmentOptions.TopLeft);
            UIFactory.Size(note, cw - 8, 44);

            var r = Row();
            F.Button(r, "Tamam", () => App.UI.Show(ScreenId.Menu), BtnStyle.Mustard, 60);
        }

        private RectTransform Section(Transform parent, float w, string title)
        {
            var c = UIFactory.Box(parent, Pal.Card, 0, 1, "Section");
            ((RectTransform)c.parent).sizeDelta = new Vector2(w, 176);
            var col = UIFactory.Stretch(UIFactory.Column(c, 1, TextAnchor.UpperLeft), 3);
            var t = F.Text(col, title, 8, Pal.Ink, TextAlignmentOptions.TopLeft);
            UIFactory.Size(t, w - 8, 11);
            return col;
        }
    }
}
