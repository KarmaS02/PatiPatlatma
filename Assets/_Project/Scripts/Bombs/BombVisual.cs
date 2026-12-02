using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>Bomba karelerini fitil ilerledikçe hızlanarak değiştirir (oyuncuya "kaç!" sinyali).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BombVisual : MonoBehaviour
    {
        [SerializeField] private Bomb bomb;
        [SerializeField] private Sprite[] frames = System.Array.Empty<Sprite>();
        [SerializeField] private float minFps = 2f;
        [SerializeField] private float maxFps = 12f;

        private SpriteRenderer _renderer;
        private float _phase;

        public void Configure(Bomb owner, Sprite[] sprites)
        {
            bomb = owner;
            frames = sprites;
        }

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        private void OnEnable() => _phase = 0f;

        private void Update()
        {
            if (frames.Length == 0) return;
            float fps = Mathf.Lerp(minFps, maxFps, bomb != null ? bomb.Urgency : 0f);
            _phase += fps * Time.deltaTime;
            _renderer.sprite = frames[(int)_phase % frames.Length];
        }
    }
}
