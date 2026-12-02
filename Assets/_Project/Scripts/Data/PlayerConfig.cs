using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>Oyuncunun başlangıç değerleri. Salt-okunur veridir; runtime durumu PlayerStats'ta tutulur.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Config/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Min(1)] [SerializeField] private int startingLives = 3;
        [Tooltip("Saniyedeki hücre sayısı")]
        [Min(0.5f)] [SerializeField] private float moveSpeed = 4.5f;
        [Min(0.5f)] [SerializeField] private float maxMoveSpeed = 8f;
        [Min(1)] [SerializeField] private int startingBombs = 1;
        [Min(1)] [SerializeField] private int startingRange = 2;
        [Min(0f)] [SerializeField] private float invulnerabilityDuration = 2f;

        public int StartingLives => startingLives;
        public float MoveSpeed => moveSpeed;
        public float MaxMoveSpeed => maxMoveSpeed;
        public int StartingBombs => startingBombs;
        public int StartingRange => startingRange;
        public float InvulnerabilityDuration => invulnerabilityDuration;

        /// <summary>Testler ve kod içi kurulum için.</summary>
        public static PlayerConfig CreateRuntime(float speed = 4.5f, int bombs = 1, int range = 2, int lives = 3)
        {
            var c = CreateInstance<PlayerConfig>();
            c.moveSpeed = speed;
            c.startingBombs = bombs;
            c.startingRange = range;
            c.startingLives = lives;
            return c;
        }
    }
}
