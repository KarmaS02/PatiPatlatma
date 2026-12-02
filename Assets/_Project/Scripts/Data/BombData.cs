using PatiPatlatma.Bombs;
using UnityEngine;

namespace PatiPatlatma.Data
{
    /// <summary>
    /// Bir bomba tipinin salt-okunur verisi. Hangi pattern'i kullanacağına prefab'daki Bomb alt sınıfı karar verir
    /// (polymorphism); burada yalnızca sayısal ayarlar ve görsel tema bulunur.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Bomb Data", fileName = "BombData")]
    public sealed class BombData : ScriptableObject
    {
        [SerializeField] private string displayName = "Yün Yumağı";
        [SerializeField] private Sprite icon;
        [SerializeField] private Bomb prefab;

        [Header("Patlama")]
        [Min(0.1f)] [SerializeField] private float fuseTime = 2.5f;
        [Tooltip("Oyuncunun menziline eklenir (lazer +1, kapan -1 gibi).")]
        [SerializeField] private int rangeModifier;
        [Min(0)] [SerializeField] private int damage = 1;
        [SerializeField] private ExplosionVisual visual = ExplosionVisual.Fire;

        [Header("Tipe özel")]
        [Tooltip("Buz: donma süresi (sn).")]
        [Min(0f)] [SerializeField] private float freezeDuration;
        [Tooltip("Lazer: her kolda delinebilecek engel sayısı.")]
        [Min(0)] [SerializeField] private int pierceCount;
        [Tooltip("Kapan: bırakıldıktan sonra kurulma süresi (sn).")]
        [Min(0f)] [SerializeField] private float armDelay;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public Bomb Prefab => prefab;
        public float FuseTime => fuseTime;
        public int RangeModifier => rangeModifier;
        public int Damage => damage;
        public ExplosionVisual Visual => visual;
        public float FreezeDuration => freezeDuration;
        public int PierceCount => pierceCount;
        public float ArmDelay => armDelay;

#if UNITY_EDITOR
        /// <summary>Editor asset üreticisi ve testler için tek giriş noktası.</summary>
        public void EditorConfigure(string name, Sprite iconSprite, Bomb bombPrefab, float fuse, int rangeMod, int dmg,
            ExplosionVisual vis, float freeze = 0f, int pierce = 0, float arm = 0f)
        {
            displayName = name;
            icon = iconSprite;
            prefab = bombPrefab;
            fuseTime = fuse;
            rangeModifier = rangeMod;
            damage = dmg;
            visual = vis;
            freezeDuration = freeze;
            pierceCount = pierce;
            armDelay = arm;
        }
#endif
    }
}
