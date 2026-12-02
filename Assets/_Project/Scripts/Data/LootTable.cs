using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>
    /// Kırılan kutudan ne çıkacağı: önce <see cref="DropChance"/> ile "bir şey çıkar mı?",
    /// sonra power-up'ların <see cref="PowerUpData.DropWeight"/> ağırlıklarıyla "hangisi?".
    /// Zar değerleri dışarıdan verilir; böylece tablo saf ve test edilebilir kalır.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Loot Table", fileName = "LootTable")]
    public sealed class LootTable : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float dropChance = 0.35f;
        [SerializeField] private List<PowerUpData> powerUps = new();

        public float DropChance => dropChance;
        public IReadOnlyList<PowerUpData> PowerUps => powerUps;

        /// <param name="chanceRoll">[0,1) — düşme zarı.</param>
        /// <param name="pickRoll">[0,1) — seçim zarı.</param>
        public PowerUpData Roll(float chanceRoll, float pickRoll)
        {
            if (chanceRoll >= dropChance) return null;

            float total = 0f;
            foreach (var p in powerUps)
                if (p != null) total += p.DropWeight;
            if (total <= 0f) return null;

            float target = Mathf.Clamp01(pickRoll) * total;
            PowerUpData last = null;
            foreach (var p in powerUps)
            {
                if (p == null || p.DropWeight <= 0f) continue;
                last = p;
                target -= p.DropWeight;
                if (target < 0f) return p;
            }

            return last; // pickRoll == 1 kenar durumu
        }

#if UNITY_EDITOR
        public void EditorConfigure(float chance, IEnumerable<PowerUpData> entries)
        {
            dropChance = chance;
            powerUps = new List<PowerUpData>(entries);
        }
#endif
    }
}
