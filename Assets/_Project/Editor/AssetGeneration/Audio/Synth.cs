using System;
using System.Collections.Generic;

namespace PatiPatlatma.Editor.AssetGeneration.Synthesis
{
    public enum Wave
    {
        Sine,
        Square,
        Triangle,
        Saw,
        Noise,
    }

    /// <summary>
    /// Tek bir ses katmanı: dalga biçimi, üstel perde kayması, ADSR zarfı, vibrato ve (gürültü için) tek kutuplu alçak
    /// geçiren süzgeç. Sesler bu katmanların zaman içinde üst üste bindirilmesiyle kurulur.
    /// </summary>
    public sealed class Tone
    {
        public Wave Wave = Wave.Square;
        public float Start;
        public float Duration = 0.1f;
        public float FreqFrom = 440f;
        public float FreqTo = -1f; // <0: sabit perde
        public float Volume = 1f;
        public float Duty = 0.5f;
        public float Attack = 0.003f;
        public float Decay = 0.05f;
        public float Sustain = 0.7f;
        public float Release = 0.03f;
        public float VibratoRate;
        public float VibratoDepth; // frekans oranı (0.05 = %5)
        public float LowpassFrom = 1f; // 0..1, 1 = süzgeçsiz
        public float LowpassTo = -1f;

        public float End => Start + Duration;
    }

    /// <summary>Katmanları örneklere çeviren küçük çiptün sentezleyicisi; aynı tohumla hep aynı sesi üretir.</summary>
    public static class Synth
    {
        public const int SampleRate = 22050;

        public static float[] Render(IReadOnlyList<Tone> tones, int seed, float length = -1f, bool normalize = true)
        {
            float total = length;
            if (total <= 0f)
                foreach (var t in tones) total = Math.Max(total, t.End);

            var buffer = new float[Math.Max(1, (int)(total * SampleRate))];
            var rng = new Random(seed);
            foreach (var tone in tones) Mix(buffer, tone, rng);

            if (normalize) Normalize(buffer, 0.9f);
            return buffer;
        }

        private static void Mix(float[] buffer, Tone tone, Random rng)
        {
            int start = (int)(tone.Start * SampleRate);
            int count = (int)(tone.Duration * SampleRate);
            float freqTo = tone.FreqTo < 0f ? tone.FreqFrom : tone.FreqTo;
            float lpTo = tone.LowpassTo < 0f ? tone.LowpassFrom : tone.LowpassTo;

            double phase = 0;
            float noiseValue = 0f, filtered = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                if (index >= buffer.Length) break;
                float t = i / (float)SampleRate;
                float progress = count > 1 ? i / (float)(count - 1) : 0f;

                float freq = tone.FreqFrom * (float)Math.Pow(freqTo / tone.FreqFrom, progress);
                if (tone.VibratoDepth > 0f) freq *= 1f + tone.VibratoDepth * (float)Math.Sin(2 * Math.PI * tone.VibratoRate * t);

                double previous = phase;
                phase = (phase + freq / SampleRate) % 1.0;
                bool wrapped = phase < previous;

                float sample;
                switch (tone.Wave)
                {
                    case Wave.Sine: sample = (float)Math.Sin(2 * Math.PI * phase); break;
                    case Wave.Square: sample = phase < tone.Duty ? 1f : -1f; break;
                    case Wave.Triangle: sample = (float)(phase < 0.5 ? 4 * phase - 1 : 3 - 4 * phase); break;
                    case Wave.Saw: sample = (float)(2 * phase - 1); break;
                    default:
                        if (wrapped || i == 0) noiseValue = (float)(rng.NextDouble() * 2 - 1); // perdeli "örnekle-tut" gürültü
                        sample = noiseValue;
                        break;
                }

                float lp = tone.LowpassFrom + (lpTo - tone.LowpassFrom) * progress;
                if (lp < 1f)
                {
                    filtered += lp * (sample - filtered);
                    sample = filtered;
                }

                buffer[index] += sample * Envelope(tone, t) * tone.Volume;
            }
        }

        private static float Envelope(Tone tone, float t)
        {
            float level;
            if (t < tone.Attack) level = t / tone.Attack;
            else if (t < tone.Attack + tone.Decay) level = 1f - (1f - tone.Sustain) * ((t - tone.Attack) / tone.Decay);
            else level = tone.Sustain;

            float remaining = tone.Duration - t;
            if (tone.Release > 0f && remaining < tone.Release) level *= Math.Max(0f, remaining / tone.Release);
            return level;
        }

        public static void Normalize(float[] buffer, float peak)
        {
            float max = 0f;
            foreach (float s in buffer) max = Math.Max(max, Math.Abs(s));
            if (max < 1e-5f) return;
            float gain = peak / max;
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= gain;
        }

        /// <summary>"C5", "F#4", "Bb3" → Hz (A4 = 440).</summary>
        public static float NoteToFrequency(string note)
        {
            int[] offsets = { 9, 11, 0, 2, 4, 5, 7 }; // A B C D E F G → C'den yarım ses
            int semitone = offsets[char.ToUpperInvariant(note[0]) - 'A'];
            int pos = 1;
            if (note[pos] == '#') { semitone++; pos++; }
            else if (note[pos] == 'b') { semitone--; pos++; }
            int octave = int.Parse(note.Substring(pos));
            int midi = (octave + 1) * 12 + semitone;
            return 440f * (float)Math.Pow(2, (midi - 69) / 12.0);
        }
    }

    /// <summary>
    /// Adım dizici: her parça boşlukla ayrılmış adımlardır. Nota ("E5"), "." sus, "-" önceki notayı uzat.
    /// Davul parçasında k = kick, s = snare, h = hi-hat. Döngüde sesler adım sınırında kesilir, böylece dikişsiz döner.
    /// </summary>
    public sealed class Sequencer
    {
        private readonly float _step;
        private readonly List<Tone> _tones = new();

        public Sequencer(float bpm, int stepsPerBeat = 2) => _step = 60f / bpm / stepsPerBeat;

        public float StepLength => _step;
        public IReadOnlyList<Tone> Tones => _tones;

        public void AddMelody(string pattern, Wave wave, float volume, float duty = 0.5f, float vibrato = 0f)
        {
            var steps = Split(pattern);
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] is "." or "-") continue;
                int length = 1;
                while (i + length < steps.Length && steps[i + length] == "-") length++;
                _tones.Add(new Tone
                {
                    Wave = wave, Start = i * _step, Duration = length * _step * 0.95f,
                    FreqFrom = Synth.NoteToFrequency(steps[i]), Volume = volume, Duty = duty,
                    Attack = 0.005f, Decay = 0.08f, Sustain = 0.6f, Release = 0.03f,
                    VibratoRate = 6f, VibratoDepth = vibrato,
                });
            }
        }

        public void AddDrums(string pattern, float volume)
        {
            var steps = Split(pattern);
            for (int i = 0; i < steps.Length; i++)
            {
                float start = i * _step;
                switch (steps[i])
                {
                    case "k":
                        _tones.Add(new Tone { Wave = Wave.Sine, Start = start, Duration = 0.14f, FreqFrom = 160f, FreqTo = 45f, Volume = volume, Decay = 0.12f, Sustain = 0f, Release = 0.01f });
                        break;
                    case "s":
                        _tones.Add(new Tone { Wave = Wave.Noise, Start = start, Duration = 0.12f, FreqFrom = 6000f, Volume = volume * 0.6f, Decay = 0.1f, Sustain = 0f, Release = 0.01f, LowpassFrom = 0.5f });
                        break;
                    case "h":
                        _tones.Add(new Tone { Wave = Wave.Noise, Start = start, Duration = 0.04f, FreqFrom = 11000f, Volume = volume * 0.25f, Decay = 0.035f, Sustain = 0f, Release = 0.005f });
                        break;
                }
            }
        }

        private static string[] Split(string pattern) => pattern.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
