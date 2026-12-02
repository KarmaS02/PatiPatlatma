using System;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Grid;
using PatiPatlatma.Interfaces;
using PatiPatlatma.PowerUps;
using UnityEngine;

namespace PatiPatlatma.MapObjects
{
    /// <summary>
    /// Karton kutu: alevi durdurur ama ilk patlamada yırtılır. Kırılınca <see cref="LootTable"/>'dan zar atar
    /// ve çıkan power-up'ı <see cref="PowerUpFactory"/>'ye ürettirir (kutu power-up yaratmayı bilmez).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class DestructibleBlock : MapObject
    {
        [SerializeField] private Sprite brokenSprite;
        [SerializeField, Min(0f)] private float breakDuration = 0.35f;
        [SerializeField] private LootTable loot;

        /// <summary>Skor ve istatistik için (Faz 5).</summary>
        public static event Action<DestructibleBlock> AnyBroken;

        public LootTable Loot => loot;

        public void Configure(LootTable lootTable) => loot = lootTable;

        public override void OnExplosionHit(ExplosionContext context)
        {
            if (IsRemoved) return;

            var cell = Position;
            if (brokenSprite != null) GetComponent<SpriteRenderer>().sprite = brokenSprite;
            Remove(breakDuration);
            DropLoot(cell);
            AnyBroken?.Invoke(this);
        }

        private void DropLoot(GridPosition cell)
        {
            if (loot == null) return;
            var drop = loot.Roll(UnityEngine.Random.value, UnityEngine.Random.value);
            if (drop != null && ServiceLocator.TryGet(out PowerUpFactory factory)) factory.Spawn(drop, cell);
        }
    }
}
