using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.Audio
{
    /// <summary>
    /// Pati Arena sesleri (referans: sfx). Klipler açılışta koddan sentezlenir: frekans ve ses seviyesi üstel
    /// rampa ile değişen tek osilatör; "boom" alçak geçiren süzgeçten geçmiş, sönen gürültü.
    /// </summary>
    public sealed class ArenaAudio : MonoBehaviour
    {
        private const int Rate = 44100;
        private readonly Dictionary<string, AudioClip> _clips = new();
        private AudioSource[] _src;
        private int _next;
        private float _lastBoom = -1;

        public bool Muted { get; set; }

        private void Awake()
        {
            _src = new AudioSource[8];
            for (int i = 0; i < _src.Length; i++)
            {
                _src[i] = gameObject.AddComponent<AudioSource>();
                _src[i].playOnAwake = false;
            }

            _clips["place"] = Tone("square", 260, 180, .06f, .06f);
            _clips["pick"] = Tone("sine", 660, 1320, .14f, .12f);
            _clips["hit"] = Tone("square", 320, 90, .22f, .1f);
            _clips["kick"] = Tone("triangle", 200, 500, .1f, .12f);
            _clips["tp"] = Tone("sine", 300, 1200, .2f, .08f);
            _clips["curse"] = Tone("sawtooth", 400, 120, .3f, .06f);
            _clips["win"] = Tone("triangle", 523, 1046, .45f, .12f);
            _clips["tick"] = Tone("square", 880, 880, .05f, .05f);
            _clips["boom"] = Boom();
        }

        public void Play(string id)
        {
            if (Muted || !_clips.TryGetValue(id, out var clip)) return;
            if (id == "boom")
            {
                if (Time.unscaledTime - _lastBoom < .07f) return;
                _lastBoom = Time.unscaledTime;
            }
            var s = _src[_next];
            _next = (_next + 1) % _src.Length;
            s.PlayOneShot(clip);
        }

        private static float Wave(string type, double ph)
        {
            double f = ph - System.Math.Floor(ph);
            return type switch
            {
                "square" => f < .5 ? 1 : -1,
                "triangle" => (float)(f < .5 ? 4 * f - 1 : 3 - 4 * f),
                "sawtooth" => (float)(2 * f - 1),
                _ => Mathf.Sin((float)(ph * 2 * System.Math.PI)),
            };
        }

        private static AudioClip Tone(string type, float f1, float f2, float d, float vol)
        {
            int n = Mathf.CeilToInt(d * Rate);
            var data = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = f1 * Mathf.Pow(f2 / f1, t);
                float g = vol * Mathf.Pow(.001f / vol, t);
                ph += f / Rate;
                data[i] = Wave(type, ph) * g;
            }
            var c = AudioClip.Create(type + f1, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip Boom()
        {
            int n = (int)(Rate * .35f);
            var data = new float[n];
            float y = 0, a = 1 - Mathf.Exp(-2 * Mathf.PI * 900f / Rate);
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float k = 1 - (float)i / n;
                float x = (float)(rnd.NextDouble() * 2 - 1) * k * k;
                y += a * (x - y);
                data[i] = y * .35f * 2.2f;
            }
            var c = AudioClip.Create("boom", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
