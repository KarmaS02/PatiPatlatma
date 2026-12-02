using PatiPatlatma.Entities.Enemies;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>
    /// Bir düşman tipinin salt-okunur verisi. Hangi stratejiyi kullanacağına prefab'daki Enemy alt sınıfı karar verir
    /// (BombData ile aynı yaklaşım); burada yalnızca sayısal ayarlar bulunur.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Enemy Data", fileName = "EnemyData")]
    public sealed class EnemyData : ScriptableObject
    {
        [SerializeField] private string displayName = "Robot Süpürge";
        [SerializeField] private Enemy prefab;

        [Header("Gövde")]
        [SerializeField, Min(1)] private int maxHealth = 1;
        [SerializeField, Min(0.1f)] private float moveSpeed = 2.5f;
        [SerializeField, Min(1f)] private float chaseSpeedMultiplier = 1f;
        [SerializeField, Min(0)] private int contactDamage = 1;
        [SerializeField, Min(0f)] private float despawnDelay = 1f;

        [Header("Algı")]
        [Tooltip("Oyuncuyu fark etme mesafesi (Manhattan, hücre).")]
        [SerializeField, Min(0)] private int detectionRange = 5;

        [Header("Ödül")]
        [SerializeField, Min(0)] private int scoreValue = 100;

        [Header("Bomba bırakan düşman")]
        [SerializeField] private BombData bombData;
        [SerializeField, Min(1)] private int bombRange = 2;
        [SerializeField, Min(0f)] private float bombCooldown = 4f;

        public string DisplayName => displayName;
        public Enemy Prefab => prefab;
        public int MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float ChaseSpeedMultiplier => chaseSpeedMultiplier;
        public int ContactDamage => contactDamage;
        public float DespawnDelay => despawnDelay;
        public int DetectionRange => detectionRange;
        public int ScoreValue => scoreValue;
        public BombData BombData => bombData;
        public int BombRange => bombRange;
        public float BombCooldown => bombCooldown;

#if UNITY_EDITOR
        public void EditorConfigure(string name, Enemy enemyPrefab, float speed, int detection, int score,
            float chaseMultiplier = 1f, int health = 1, BombData bomb = null, int bombExplosionRange = 2, float cooldown = 4f)
        {
            displayName = name;
            prefab = enemyPrefab;
            moveSpeed = speed;
            detectionRange = detection;
            scoreValue = score;
            chaseSpeedMultiplier = chaseMultiplier;
            maxHealth = health;
            bombData = bomb;
            bombRange = bombExplosionRange;
            bombCooldown = cooldown;
        }
#endif
    }
}
