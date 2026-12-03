using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Audio;
using PatiPatlatma.Data;
using PatiPatlatma.Editor.AssetGeneration;
using PatiPatlatma.Editor.AssetGeneration.Synthesis;
using PatiPatlatma.Grid;
using PatiPatlatma.Level;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

namespace PatiPatlatma.Tests.EditMode
{
    /// <summary>Faz 6: ses kütüphanesi, sentezleyici, sprite atlasları ve kampanya bölümleri.</summary>
    public class PolishTests
    {
        // ---------- Ses ----------

        [Test]
        public void SoundLibrary_HasAClipForEverySoundId()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(ProceduralAudioGenerator.LibraryPath);
            Assert.IsNotNull(library, "SoundLibrary üretilmiş olmalı.");
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                if (id == SoundId.None) continue;
                Assert.IsTrue(library.TryGet(id, out var entry), $"{id} için klip yok.");
                Assert.IsTrue(entry.clips.All(c => c != null && c.length > 0f), $"{id} klipleri boş.");
            }
        }

        [Test]
        public void SoundLibrary_MusicIsCategorizedAsMusic_EffectsAreShort()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(ProceduralAudioGenerator.LibraryPath);
            library.TryGet(SoundId.GameMusic, out var music);
            library.TryGet(SoundId.Explosion, out var explosion);
            library.TryGet(SoundId.UIClick, out var click);
            Assert.AreEqual(SoundCategory.Music, music.category);
            Assert.Greater(music.clips[0].length, 8f, "Müzik döngüsü.");
            Assert.AreEqual(SoundCategory.UI, click.category);
            Assert.Less(explosion.clips[0].length, 1.5f);
            Assert.GreaterOrEqual(explosion.clips.Length, 2, "Patlamada çeşitlilik için iki varyant.");
        }

        [Test]
        public void GameManagerPrefab_RoutesEveryAudioSourceToAMixerGroup()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIAssetGenerator.GameManagerPrefabPath);
            var groups = prefab.GetComponentsInChildren<AudioSource>(true).Select(s => s.outputAudioMixerGroup).ToList();
            Assert.IsNotEmpty(groups);
            Assert.IsTrue(groups.All(g => g != null), "Her kaynak bir mikser grubuna bağlı olmalı.");
            CollectionAssert.IsSupersetOf(groups.Select(g => g.name).Distinct().ToList(), new[] { "Music", "SFX", "UI" });
            Assert.IsNotNull(prefab.GetComponentInChildren<AudioService>(true));
        }

        [TestCase("A4", 440f)]
        [TestCase("A5", 880f)]
        [TestCase("C4", 261.63f)]
        [TestCase("F#3", 185.00f)]
        [TestCase("Bb2", 116.54f)]
        public void Synth_NoteToFrequency(string note, float hz) => Assert.AreEqual(hz, Synth.NoteToFrequency(note), 0.05f);

        [Test]
        public void Synth_Render_IsDeterministicAndNormalized()
        {
            var tones = new[] { new Tone { Wave = Wave.Noise, Duration = 0.2f, FreqFrom = 4000f } };
            var a = Synth.Render(tones, seed: 5);
            var b = Synth.Render(tones, seed: 5);
            CollectionAssert.AreEqual(a, b);
            Assert.AreEqual((int)(0.2f * Synth.SampleRate), a.Length);
            Assert.AreEqual(0.9f, a.Max(Mathf.Abs), 1e-4f);
        }

        [Test]
        public void Sequencer_HoldExtendsNote_RestIsSilent()
        {
            var seq = new Sequencer(120f); // sekizlik = 0.25 sn
            seq.AddMelody("C5 - - . E5", Wave.Square, 1f);
            Assert.AreEqual(2, seq.Tones.Count);
            Assert.AreEqual(0.75f * 0.95f, seq.Tones[0].Duration, 1e-4f);
            Assert.AreEqual(1f, seq.Tones[1].Start, 1e-4f);
        }

        [Test]
        public void WavWriter_WritesPcmHeaderAndSamples()
        {
            var bytes = WavWriter.Encode(new[] { 0f, 1f, -1f }, 22050);
            Assert.AreEqual(44 + 6, bytes.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
            Assert.AreEqual(22050, BitConverter.ToInt32(bytes, 24));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(bytes, 46));
            Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(bytes, 48));
        }

        // ---------- Sprite atlas ----------

        [Test]
        public void SpriteAtlases_AreGenerated_WithPixelArtSettings()
        {
            Assert.AreEqual(SpritePackerMode.SpriteAtlasV2, EditorSettings.spritePackerMode);
            foreach (var (name, _) in SpriteAtlasGenerator.Atlases)
            {
                var importer = AssetImporter.GetAtPath(SpriteAtlasGenerator.AtlasPath(name)) as SpriteAtlasImporter;
                Assert.IsNotNull(importer, $"{name} atlası yok.");
                Assert.IsTrue(importer.includeInBuild);
                Assert.AreEqual(FilterMode.Point, importer.textureSettings.filterMode);
                Assert.IsFalse(importer.textureSettings.generateMipMaps);
                Assert.IsFalse(importer.packingSettings.enableRotation);
                Assert.IsFalse(importer.packingSettings.enableTightPacking);
            }
        }

        // ---------- Bölümler ----------

        [Test]
        public void Catalog_ContainsCampaignInOrder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(UIAssetGenerator.CatalogPath);
            Assert.AreEqual(LevelAssetGenerator.CampaignLevelIds.Length, catalog.Count);
            for (int i = 0; i < catalog.Count; i++) Assert.AreEqual(LevelAssetGenerator.CampaignLevelIds[i], catalog[i].name);
            Assert.IsNull(catalog.NextAfter(catalog[catalog.Count - 1]), "Son bölümden sonra bölüm yok.");
        }

        [TestCase(LevelAssetGenerator.FirstLayout)]
        [TestCase(LevelAssetGenerator.SecondLayout)]
        [TestCase(LevelAssetGenerator.ThirdLayout)]
        public void CampaignLayout_EveryEnemyAndPortalIsReachableFromSpawn(string text)
        {
            var layout = LevelLayout.Parse(text);
            Assert.AreEqual(15, layout.Width);
            Assert.AreEqual(13, layout.Height);
            Assert.Greater(layout.EnemySpawns.Count, 0);

            // Kutular ve süt kutuları patlatılabilir: yürünebilir say. Duvar, kitaplık ve koltuk kalıcı engeldir.
            var reached = new HashSet<GridPosition> { layout.PlayerSpawn };
            var queue = new Queue<GridPosition>(reached);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in new[] { new GridPosition(1, 0), new GridPosition(-1, 0), new GridPosition(0, 1), new GridPosition(0, -1) })
                {
                    var n = new GridPosition(p.X + d.X, p.Y + d.Y);
                    if (n.X < 0 || n.Y < 0 || n.X >= layout.Width || n.Y >= layout.Height) continue;
                    var kind = layout[n];
                    if (LevelLayout.IsTerrainWall(kind) || kind == CellKind.Furniture || !reached.Add(n)) continue;
                    queue.Enqueue(n);
                }
            }

            foreach (var (_, cell) in layout.EnemySpawns) Assert.IsTrue(reached.Contains(cell), $"Düşman {cell} erişilemez.");
            foreach (var (a, b) in layout.PortalPairs) Assert.IsTrue(reached.Contains(a) && reached.Contains(b), "Kapı erişilemez.");
        }
    }
}
