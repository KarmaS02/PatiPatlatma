using System;
using System.Collections.Generic;
using PatiPatlatma.Bombs;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>Patlama görselleri: her tema için merkez / kol / uç kareleri (uç sağa bakacak şekilde çizilir).</summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Flame Sprite Library", fileName = "FlameSpriteLibrary")]
    public sealed class FlameSpriteLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class FlameSet
        {
            public ExplosionVisual visual;
            public Sprite[] center = Array.Empty<Sprite>();
            public Sprite[] arm = Array.Empty<Sprite>();
            public Sprite[] end = Array.Empty<Sprite>();

            public Sprite[] For(ExplosionSegment segment) => segment switch
            {
                ExplosionSegment.Center => center,
                ExplosionSegment.Arm => arm,
                _ => end,
            };
        }

        [SerializeField] private List<FlameSet> sets = new();

        public void SetSets(List<FlameSet> newSets) => sets = newSets;

        public Sprite[] GetFrames(ExplosionVisual visual, ExplosionSegment segment)
        {
            foreach (var set in sets)
                if (set.visual == visual) return set.For(segment);
            return sets.Count > 0 ? sets[0].For(segment) : Array.Empty<Sprite>();
        }
    }
}
