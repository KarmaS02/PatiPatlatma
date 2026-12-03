using TMPro;
using UnityEngine;

namespace PatiPatlatma.Arena.UI
{
    /// <summary>Oyun alanı üstü: süre kutusu ve tur başı geri sayımı (referans: drawBoard sonu).</summary>
    public sealed class BoardOverlay
    {
        private readonly ArenaApp _app;
        private readonly RectTransform _timer, _intro;
        private readonly UnityEngine.UI.Image _timerFill;
        private readonly TextMeshProUGUI _timerText, _introLine, _introBig;
        private readonly UIFactory _f;


        public BoardOverlay(ArenaApp app, UIFactory f, RectTransform canvas)
        {
            _app = app;
            _f = f;
            var area = UIFactory.Place(UIFactory.Node("BoardOverlay", canvas), Vector2.zero, ArenaScreen.BoardRect.position, ArenaScreen.BoardRect.size);

            var tc = UIFactory.Box(area, Pal.Cream, 0, 1, "Timer");
            _timer = (RectTransform)tc.parent;
            UIFactory.Place(_timer, new Vector2(.5f, 1), new Vector2(0, -2), new Vector2(40, 12));
            _timerFill = UIFactory.FillOf(tc);
            _timerText = f.Text(tc, "", 8);
            _timerText.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.Stretch(_timerText.rectTransform);

            _intro = UIFactory.Node("Intro", area);
            UIFactory.Place(_intro, new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, 47));
            var bg = UIFactory.Img(_intro, new Color32(0x3a, 0x25, 0x16, 0xcc), null, "Bg");
            UIFactory.Stretch(bg.rectTransform);
            _introLine = f.Text(_intro, "", 8, Pal.Mus);
            UIFactory.Place(_introLine.rectTransform, new Vector2(.5f, 1), new Vector2(0, -4), new Vector2(236, 11));
            _introBig = f.Text(_intro, "", 24, Pal.Cream);
            _introBig.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.Place(_introBig.rectTransform, new Vector2(.5f, 0), new Vector2(0, 4), new Vector2(236, 28));
        }

        public void Tick()
        {
            var m = _app.Match;
            bool on = m != null && m.Board != null;
            _timer.gameObject.SetActive(on);
            _intro.gameObject.SetActive(on && m.State == MatchState.Intro);
            if (!on) return;

            float left = Mathf.Max(0, m.Rules.Time - m.RoundT);
            string txt = left > 0 ? $"{Mathf.FloorToInt(left / 60)}:{Mathf.FloorToInt(left % 60):00}" : "Ani ölüm!";
            if (_timerText.text != txt)
            {
                _timerText.text = txt;
                _timer.sizeDelta = new Vector2(_f.Width(txt) + 10, 12);
                _timerFill.color = left > 0 ? Pal.Cream : PatiPatlatma.Arena.Art.PixelGrid.Hex("#e8455c");
                _timerText.color = left > 0 ? Pal.Ink : Pal.White;
            }

            if (m.State == MatchState.Intro)
            {
                int n = Mathf.CeilToInt(m.IntroT - .6f);
                _introBig.text = n > 0 ? n.ToString() : "Başla!";
                _introLine.text = $"{m.RoundNo}. tur - {m.Arena.Name} - {m.Arena.Mech}";
            }
        }
    }
}
