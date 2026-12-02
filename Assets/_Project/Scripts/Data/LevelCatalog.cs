using System;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>Oynanış sırası ve sahne adları. Menü "Oyna" deyince ilk bölüm, "Sonraki" deyince sıradaki yüklenir.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private LevelData[] levels = Array.Empty<LevelData>();
        [SerializeField] private string menuScene = "MainMenu";
        [SerializeField] private string gameplayScene = "Gameplay";

        public int Count => levels.Length;
        public LevelData First => levels.Length > 0 ? levels[0] : null;
        public string MenuScene => menuScene;
        public string GameplayScene => gameplayScene;

        public LevelData this[int index] => levels[index];

        public int IndexOf(LevelData level) => Array.IndexOf(levels, level);

        /// <summary>Sıradaki bölüm; son bölümse ya da katalogda yoksa null.</summary>
        public LevelData NextAfter(LevelData level)
        {
            int i = IndexOf(level);
            return i >= 0 && i + 1 < levels.Length ? levels[i + 1] : null;
        }

        public void Configure(LevelData[] orderedLevels, string menu, string gameplay)
        {
            levels = orderedLevels ?? Array.Empty<LevelData>();
            menuScene = menu;
            gameplayScene = gameplay;
        }
    }
}
