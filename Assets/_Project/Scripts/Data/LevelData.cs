using PatiPatlatma.Level;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>
    /// Bir bölümün tamamı: metin harita, rastgele kutu yoğunluğu, süre, ganimet ve izinli bombalar.
    /// Salt-okunurdur; <see cref="LevelBuilder"/> bundan sahneyi kurar. Düşman listesi Faz 4'te eklenir.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Level Data", fileName = "LevelData")]
    public sealed class LevelData : ScriptableObject
    {
        [SerializeField] private string displayName = "Oturma Odası";
        [SerializeField] private LevelTheme theme;

        [Tooltip(LevelLayout.Legend)]
        [SerializeField, TextArea(13, 30)] private string layout;

        [Header("Rastgele kutular")]
        [SerializeField, Range(0f, 1f)] private float destructibleDensity = 0.5f;
        [SerializeField] private int randomSeed = 1;
        [Tooltip("Oyuncunun çevresinde kutu konmayacak Manhattan yarıçapı.")]
        [SerializeField, Min(0)] private int safeRadius = 2;

        [Header("Kurallar")]
        [SerializeField, Min(0f)] private float timeLimit = 180f;
        [SerializeField] private LootTable lootTable;
        [SerializeField] private BombData[] allowedBombTypes = System.Array.Empty<BombData>();
        [SerializeField, Min(1)] private int barrelRange = 2;

        [Header("Düşmanlar")]
        [Tooltip("Haritadaki '1' bu listenin ilk öğesini, '2' ikincisini doğurur.")]
        [SerializeField] private EnemyData[] enemyRoster = System.Array.Empty<EnemyData>();

        public string DisplayName => displayName;
        public LevelTheme Theme => theme;
        public string Layout => layout;
        public float DestructibleDensity => destructibleDensity;
        public int RandomSeed => randomSeed;
        public int SafeRadius => safeRadius;
        public float TimeLimit => timeLimit;
        public LootTable LootTable => lootTable;
        public BombData[] AllowedBombTypes => allowedBombTypes;
        public int BarrelRange => barrelRange;
        public EnemyData[] EnemyRoster => enemyRoster;

        public LevelLayout ParseLayout() => LevelLayout.Parse(layout);

#if UNITY_EDITOR
        public void EditorConfigure(string name, LevelTheme levelTheme, string map, float density, int seed, int safe,
            float time, LootTable loot, BombData[] bombs, EnemyData[] enemies = null, int barrelExplosionRange = 2)
        {
            displayName = name;
            theme = levelTheme;
            layout = map;
            destructibleDensity = density;
            randomSeed = seed;
            safeRadius = safe;
            timeLimit = time;
            lootTable = loot;
            allowedBombTypes = bombs;
            barrelRange = barrelExplosionRange;
            enemyRoster = enemies ?? System.Array.Empty<EnemyData>();
        }
#endif
    }
}
