using PatiPatlatma.Core.Events;
using PatiPatlatma.Core.States;
using UnityEngine;

namespace PatiPatlatma.Audio
{
    /// <summary>
    /// Kalıcı ses çalar (GameManager prefab'ında). Ses kanalını ve oyun durumu kanalını dinler; oyun kodu
    /// AudioSource bilmez. Efektler havuzdaki kaynaklardan sırayla çalınır; müzik durum değişince değişir.
    /// Kaynakların mikser grupları (Music/SFX/UI) prefab'da atanmıştır.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        [SerializeField] private GameEventChannels channels;
        [SerializeField] private SoundLibrary library;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource uiSource;
        [SerializeField] private AudioSource[] sfxSources = System.Array.Empty<AudioSource>();
        [SerializeField, Range(0f, 1f)] private float pausedMusicVolume = 0.35f;

        private int _nextSfx;
        private float _musicVolume = 1f;

        public SoundId CurrentMusic { get; private set; }
        public SoundId LastPlayed { get; private set; }
        public int PlayedCount { get; private set; }

        public void Configure(GameEventChannels eventChannels, SoundLibrary soundLibrary, AudioSource music, AudioSource ui, AudioSource[] sfx)
        {
            channels = eventChannels;
            library = soundLibrary;
            musicSource = music;
            uiSource = ui;
            sfxSources = sfx;
        }

        private void OnEnable()
        {
            if (channels == null) return;
            channels.OnSound.Subscribe(Play, replay: false);
            channels.OnStateChanged.Subscribe(OnStateChanged);
        }

        private void OnDisable()
        {
            if (channels == null) return;
            channels.OnSound.Unsubscribe(Play);
            channels.OnStateChanged.Unsubscribe(OnStateChanged);
        }

        public void Play(SoundId id)
        {
            if (library == null || !library.TryGet(id, out var entry)) return;
            if (entry.category == SoundCategory.Music)
            {
                PlayMusic(id);
                return;
            }

            var source = entry.category == SoundCategory.UI ? uiSource : NextSfxSource();
            if (source == null) return;

            source.pitch = 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            source.PlayOneShot(entry.clips[Random.Range(0, entry.clips.Length)], entry.volume);
            LastPlayed = id;
            PlayedCount++;
        }

        public void PlayMusic(SoundId id)
        {
            if (musicSource == null) return;
            if (id == SoundId.None || library == null || !library.TryGet(id, out var entry))
            {
                musicSource.Stop();
                CurrentMusic = SoundId.None;
                return;
            }

            if (CurrentMusic == id && musicSource.isPlaying) return;
            CurrentMusic = id;
            _musicVolume = entry.volume;
            musicSource.clip = entry.clips[0];
            musicSource.loop = true;
            musicSource.volume = _musicVolume;
            musicSource.Play();
        }

        private AudioSource NextSfxSource()
        {
            if (sfxSources.Length == 0) return null;
            var source = sfxSources[_nextSfx];
            _nextSfx = (_nextSfx + 1) % sfxSources.Length;
            return source;
        }

        /// <summary>Durum → müzik: menü ve oyun ayrı döngü; duraklatmada kısılır; sonuçta müzik susar, jingle çalar.</summary>
        private void OnStateChanged(GameStateId state)
        {
            if (musicSource != null) musicSource.volume = state == GameStateId.Paused ? _musicVolume * pausedMusicVolume : _musicVolume;

            switch (state)
            {
                case GameStateId.MainMenu:
                    PlayMusic(SoundId.MenuMusic);
                    break;
                case GameStateId.Playing:
                    PlayMusic(SoundId.GameMusic);
                    break;
                case GameStateId.Win:
                    PlayMusic(SoundId.None);
                    Play(SoundId.WinJingle);
                    break;
                case GameStateId.Lose:
                    PlayMusic(SoundId.None);
                    Play(SoundId.LoseJingle);
                    break;
            }
        }
    }
}
