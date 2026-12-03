using System;
using UnityEngine;

namespace PatiPatlatma.Audio
{
    /// <summary>Oyundaki her sesin kimliği. Oyun kodu klip bilmez, yalnızca bu kimliği yayınlar.</summary>
    public enum SoundId
    {
        None,
        UIClick,
        BombPlace,
        Explosion,
        IceBlast,
        LaserZap,
        BoxBreak,
        PowerUp,
        EnemyDefeat,
        PlayerHurt,
        PlayerDeath,
        WinJingle,
        LoseJingle,
        MenuMusic,
        GameMusic,
    }

    /// <summary>Sesin gideceği mikser grubu.</summary>
    public enum SoundCategory
    {
        Sfx,
        UI,
        Music,
    }

    /// <summary>
    /// Kimlik → klip(ler) eşlemesi (salt-okunur veri). Birden çok klip varsa rastgele biri çalınır; perde sapması
    /// aynı sesin art arda tekrarında "makineli tüfek" etkisini kırar.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Audio/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SoundId id;
            public SoundCategory category;
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = 1f;
            [Range(0f, 0.5f)] public float pitchJitter;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public int Count => entries.Length;

        public bool TryGet(SoundId id, out Entry entry)
        {
            foreach (var e in entries)
            {
                if (e.id != id) continue;
                entry = e;
                return e.clips is { Length: > 0 };
            }

            entry = null;
            return false;
        }

        public void Configure(Entry[] all) => entries = all ?? Array.Empty<Entry>();
    }
}
