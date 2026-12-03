using System.Collections.Generic;
using System.IO;
using PatiPatlatma.Audio;
using PatiPatlatma.Editor.AssetGeneration.Synthesis;
using UnityEditor;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Bütün sesleri koddan üretir: her ses <see cref="Tone"/> katmanlarından kurulur, WAV olarak yazılır ve içe aktarma
    /// ayarları türüne göre verilir (efekt: belleğe açılmış PCM, müzik: sıkıştırılmış Vorbis). Sonra kimlik → klip
    /// eşlemesini tutan <see cref="SoundLibrary"/> doldurulur.
    /// </summary>
    public static class ProceduralAudioGenerator
    {
        public const string AudioFolder = "Assets/_Project/Audio";
        public const string SfxFolder = AudioFolder + "/SFX";
        public const string MusicFolder = AudioFolder + "/Music";
        public const string MixerPath = AudioFolder + "/Mixers/GameMixer.mixer";
        public const string LibraryPath = AudioFolder + "/SoundLibrary.asset";

        private sealed class SoundSpec
        {
            public SoundId Id;
            public SoundCategory Category;
            public float Volume = 1f;
            public float PitchJitter;
            public readonly List<(string name, float[] samples)> Variants = new();
        }

        [MenuItem("Tools/Cat Bomber/Generate Audio", priority = 26)]
        public static SoundLibrary Generate()
        {
            Directory.CreateDirectory(SfxFolder);
            Directory.CreateDirectory(MusicFolder);

            var specs = BuildSpecs();
            var entries = new List<SoundLibrary.Entry>();
            foreach (var spec in specs)
            {
                string folder = spec.Category == SoundCategory.Music ? MusicFolder : SfxFolder;
                var clips = new List<AudioClip>();
                foreach (var (name, samples) in spec.Variants)
                {
                    string path = $"{folder}/{name}.wav";
                    WavWriter.Write(path, samples, Synth.SampleRate);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    ConfigureImporter(path, spec.Category == SoundCategory.Music);
                    clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
                }

                entries.Add(new SoundLibrary.Entry
                {
                    id = spec.Id, category = spec.Category, clips = clips.ToArray(), volume = spec.Volume, pitchJitter = spec.PitchJitter,
                });
            }

            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.Configure(entries.ToArray());
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetGen] {entries.Count} ses üretildi.");
            return library;
        }

        private static void ConfigureImporter(string path, bool music)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            importer.loadInBackground = music;
            var settings = importer.defaultSampleSettings;
            if (music)
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
            }

            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        // ---------- Ses tasarımları ----------

        private static List<SoundSpec> BuildSpecs()
        {
            var specs = new List<SoundSpec>();

            SoundSpec Add(SoundId id, SoundCategory category, float volume, float jitter = 0f)
            {
                var spec = new SoundSpec { Id = id, Category = category, Volume = volume, PitchJitter = jitter };
                specs.Add(spec);
                return spec;
            }

            Add(SoundId.UIClick, SoundCategory.UI, 0.6f).Variants.Add(("ui_click", Synth.Render(new[]
            {
                new Tone { Wave = Wave.Square, Duty = 0.25f, Duration = 0.05f, FreqFrom = 1300f, FreqTo = 900f, Sustain = 0.5f, Decay = 0.03f, Release = 0.01f },
            }, 1)));

            Add(SoundId.BombPlace, SoundCategory.Sfx, 0.7f, 0.05f).Variants.Add(("bomb_place", Synth.Render(new[]
            {
                new Tone { Wave = Wave.Triangle, Duration = 0.14f, FreqFrom = 260f, FreqTo = 110f, Decay = 0.1f, Sustain = 0.3f, Release = 0.03f },
                new Tone { Wave = Wave.Noise, Duration = 0.05f, FreqFrom = 4000f, Volume = 0.3f, Decay = 0.04f, Sustain = 0f, LowpassFrom = 0.4f },
            }, 2)));

            var explosion = Add(SoundId.Explosion, SoundCategory.Sfx, 0.9f, 0.08f);
            for (int v = 0; v < 2; v++) explosion.Variants.Add(($"explosion_{v + 1}", Explosion(10 + v)));

            Add(SoundId.IceBlast, SoundCategory.Sfx, 0.8f, 0.05f).Variants.Add(("ice_blast", Synth.Render(new[]
            {
                new Tone { Wave = Wave.Noise, Duration = 0.45f, FreqFrom = 9000f, Volume = 0.5f, Decay = 0.3f, Sustain = 0.1f, Release = 0.1f, LowpassFrom = 0.9f, LowpassTo = 0.3f },
                new Tone { Wave = Wave.Sine, Duration = 0.12f, FreqFrom = 2093f, Volume = 0.5f, Sustain = 0.4f },
                new Tone { Wave = Wave.Sine, Start = 0.06f, Duration = 0.12f, FreqFrom = 2637f, Volume = 0.45f, Sustain = 0.4f },
                new Tone { Wave = Wave.Sine, Start = 0.12f, Duration = 0.25f, FreqFrom = 3136f, Volume = 0.4f, Sustain = 0.3f, VibratoRate = 18f, VibratoDepth = 0.01f },
            }, 3)));

            Add(SoundId.LaserZap, SoundCategory.Sfx, 0.75f, 0.05f).Variants.Add(("laser_zap", Synth.Render(new[]
            {
                new Tone { Wave = Wave.Square, Duty = 0.3f, Duration = 0.3f, FreqFrom = 1800f, FreqTo = 180f, Decay = 0.2f, Sustain = 0.4f, Release = 0.05f },
                new Tone { Wave = Wave.Saw, Duration = 0.3f, FreqFrom = 1795f, FreqTo = 178f, Volume = 0.4f, Sustain = 0.5f, Release = 0.05f },
            }, 4)));

            Add(SoundId.BoxBreak, SoundCategory.Sfx, 0.6f, 0.12f).Variants.Add(("box_break", Synth.Render(new[]
            {
                new Tone { Wave = Wave.Noise, Duration = 0.18f, FreqFrom = 3000f, FreqTo = 800f, Decay = 0.12f, Sustain = 0.1f, Release = 0.04f, LowpassFrom = 0.7f },
                new Tone { Wave = Wave.Square, Duration = 0.08f, FreqFrom = 320f, FreqTo = 140f, Volume = 0.5f, Sustain = 0.3f },
            }, 5)));

            var powerUp = new List<Tone>();
            string[] arp = { "C5", "E5", "G5", "C6", "E6" };
            for (int i = 0; i < arp.Length; i++)
                powerUp.Add(new Tone { Wave = Wave.Square, Duty = 0.25f, Start = i * 0.055f, Duration = i == arp.Length - 1 ? 0.2f : 0.06f, FreqFrom = Synth.NoteToFrequency(arp[i]), Sustain = 0.6f, Release = 0.02f });
            Add(SoundId.PowerUp, SoundCategory.Sfx, 0.7f).Variants.Add(("power_up", Synth.Render(powerUp, 6)));

            Add(SoundId.EnemyDefeat, SoundCategory.Sfx, 0.7f, 0.1f).Variants.Add(("enemy_defeat", Synth.Render(new[]
            {
                new Tone { Wave = Wave.Square, Duty = 0.5f, Duration = 0.4f, FreqFrom = 700f, FreqTo = 120f, Sustain = 0.6f, Release = 0.08f, VibratoRate = 22f, VibratoDepth = 0.08f },
            }, 7)));

            Add(SoundId.PlayerHurt, SoundCategory.Sfx, 0.8f, 0.04f).Variants.Add(("cat_mew", Meow(0.28f, 700f, 950f, 600f, 8)));
            Add(SoundId.PlayerDeath, SoundCategory.Sfx, 0.85f).Variants.Add(("cat_meow_sad", Meow(0.7f, 650f, 820f, 330f, 9)));

            Add(SoundId.WinJingle, SoundCategory.Sfx, 0.8f).Variants.Add(("jingle_win", Jingle(160f, "C5 E5 G5 C6 - - G5 C6 - - - -", "C3 . G3 . C3 . E3 G3 C4 - - -", 20)));
            Add(SoundId.LoseJingle, SoundCategory.Sfx, 0.8f).Variants.Add(("jingle_lose", Jingle(110f, "G4 - F4 - D4 - B3 - C4 - - -", "G2 - - - F2 - - - C2 - - -", 21)));

            Add(SoundId.MenuMusic, SoundCategory.Music, 0.45f).Variants.Add(("music_menu", MenuMusic()));
            Add(SoundId.GameMusic, SoundCategory.Music, 0.4f).Variants.Add(("music_game", GameMusic()));
            return specs;
        }

        private static float[] Explosion(int seed) => Synth.Render(new[]
        {
            new Tone { Wave = Wave.Noise, Duration = 0.7f, FreqFrom = 5000f, FreqTo = 900f, Attack = 0.002f, Decay = 0.25f, Sustain = 0.35f, Release = 0.35f, LowpassFrom = 0.8f, LowpassTo = 0.08f },
            new Tone { Wave = Wave.Sine, Duration = 0.45f, FreqFrom = 110f, FreqTo = 35f, Volume = 0.9f, Decay = 0.2f, Sustain = 0.4f, Release = 0.15f },
            new Tone { Wave = Wave.Noise, Start = 0.02f, Duration = 0.15f, FreqFrom = 1500f, Volume = 0.5f, Decay = 0.1f, Sustain = 0.1f, LowpassFrom = 0.3f },
        }, seed);

        /// <summary>
        /// Kedi miyavı: testere dalgası üstünde "m-i-yav" perde eğrisi (yükselip düşer) ve süzgecin açılıp kapanması
        /// ağız açılmasına benzer; hafif vibrato canlılık katar. Perde eğrisi iki katmanla parçalı kurulur.
        /// </summary>
        private static float[] Meow(float duration, float startHz, float peakHz, float endHz, int seed)
        {
            float rise = duration * 0.35f;
            return Synth.Render(new[]
            {
                new Tone { Wave = Wave.Saw, Duration = rise, FreqFrom = startHz, FreqTo = peakHz, Attack = 0.03f, Decay = 0.05f, Sustain = 0.9f, Release = 0f, LowpassFrom = 0.12f, LowpassTo = 0.45f, VibratoRate = 7f, VibratoDepth = 0.015f },
                new Tone { Wave = Wave.Saw, Start = rise, Duration = duration - rise, FreqFrom = peakHz, FreqTo = endHz, Attack = 0.001f, Decay = 0.1f, Sustain = 0.8f, Release = duration * 0.35f, LowpassFrom = 0.45f, LowpassTo = 0.08f, VibratoRate = 7f, VibratoDepth = 0.02f },
                new Tone { Wave = Wave.Sine, Duration = duration, FreqFrom = startHz * 2f, FreqTo = endHz * 2f, Volume = 0.15f, Attack = 0.04f, Sustain = 0.8f, Release = duration * 0.3f },
            }, seed);
        }

        private static float[] Jingle(float bpm, string melody, string bass, int seed)
        {
            var seq = new Sequencer(bpm);
            seq.AddMelody(melody, Wave.Square, 0.6f, 0.25f, 0.01f);
            seq.AddMelody(bass, Wave.Triangle, 0.7f);
            return Synth.Render(seq.Tones, seed);
        }

        /// <summary>Sakin menü döngüsü: Do majör, C–Am–F–G, 104 bpm, 8 ölçü.</summary>
        private static float[] MenuMusic()
        {
            var seq = new Sequencer(104f);
            seq.AddMelody(
                "E5 - G5 . C6 - G5 . | A5 - E5 . C5 - E5 . | F5 - A5 . C6 - A5 . | G5 - - . D5 - B4 . | " +
                "E5 G5 C6 . B5 . G5 . | A5 . E5 . C5 . A4 . | F5 . A5 . G5 . F5 . | D5 - - . G5 - - .",
                Wave.Square, 0.45f, 0.25f, 0.012f);
            seq.AddMelody(
                "C3 . G2 . C3 . G2 . | A2 . E2 . A2 . E2 . | F2 . C3 . F2 . C3 . | G2 . D3 . G2 . D3 . | " +
                "C3 . G2 . C3 . G2 . | A2 . E2 . A2 . E2 . | F2 . C3 . F2 . C3 . | G2 . D3 . G2 . B2 .",
                Wave.Triangle, 0.7f);
            seq.AddDrums(Repeat("k . h . s . h .", 8), 0.5f);
            return Synth.Render(seq.Tones, 30, seq.StepLength * 64);
        }

        /// <summary>Hareketli oyun döngüsü: La minör, Am–F–C–G, 138 bpm, sekizlik bas.</summary>
        private static float[] GameMusic()
        {
            var seq = new Sequencer(138f);
            seq.AddMelody(
                "A4 . C5 . E5 . A5 . | G5 - F5 . E5 . C5 . | E5 . G5 . C6 . G5 . | B5 - - . G5 . D5 . | " +
                "A5 . G5 . E5 . C5 . | F5 . A5 . C6 - A5 . | G5 . E5 . C5 . E5 . | D5 - B4 . G4 . B4 .",
                Wave.Square, 0.4f, 0.5f, 0.008f);
            seq.AddMelody(
                "A2 A2 A3 A2 A2 A2 A3 A2 | F2 F2 F3 F2 F2 F2 F3 F2 | C3 C3 C4 C3 C3 C3 C4 C3 | G2 G2 G3 G2 G2 G2 G3 G2 | " +
                "A2 A2 A3 A2 A2 A2 A3 A2 | F2 F2 F3 F2 F2 F2 F3 F2 | C3 C3 C4 C3 C3 C3 C4 C3 | G2 G2 G3 G2 G2 G2 G3 G2",
                Wave.Triangle, 0.65f);
            seq.AddDrums(Repeat("k h s h k k s h", 8), 0.55f);
            return Synth.Render(seq.Tones, 31, seq.StepLength * 64);
        }

        private static string Repeat(string bar, int count)
        {
            var parts = new string[count];
            for (int i = 0; i < count; i++) parts[i] = bar;
            return string.Join(" | ", parts);
        }
    }
}
