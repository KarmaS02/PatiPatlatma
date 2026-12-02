using PatiPatlatma.Entities.Players;
using PatiPatlatma.PowerUps;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>Bir power-up tipi: görünüşü, etkisi (Strategy SO) ve ganimet tablosundaki ağırlığı.</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Power-Up Data", fileName = "PowerUpData")]
    public sealed class PowerUpData : ScriptableObject
    {
        [SerializeField] private string displayName = "Kedi Otu";
        [SerializeField] private Sprite icon;
        [SerializeField] private PowerUpEffect effect;
        [Tooltip("LootTable içindeki göreli olasılık.")]
        [SerializeField, Min(0f)] private float dropWeight = 1f;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public PowerUpEffect Effect => effect;
        public float DropWeight => dropWeight;

        public void ApplyTo(PlayerStats stats)
        {
            if (effect != null) effect.Apply(stats);
        }

#if UNITY_EDITOR
        public void EditorConfigure(string name, Sprite iconSprite, PowerUpEffect powerUpEffect, float weight)
        {
            displayName = name;
            icon = iconSprite;
            effect = powerUpEffect;
            dropWeight = weight;
        }
#endif
    }
}
