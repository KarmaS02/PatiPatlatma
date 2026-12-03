using PatiPatlatma.Core.Events;
using UnityEngine;

namespace PatiPatlatma.FX
{
    /// <summary>
    /// Piksel hizalı kamera sarsıntısı. Sarsıntı kanalını dinler; değer şiddettir (oyun pikseli). Kaymalar tam piksel
    /// katlarıdır (1/16 birim), böylece pixel-perfect görüntü bulanıklaşmaz. Taban konum sarsıntı başlarken alınır ve
    /// bitince geri yüklenir; LevelLoader'ın ortalaması bozulmaz.
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        public const float PixelsPerUnit = 16f;

        [SerializeField] private GameEventChannels channels;
        [SerializeField] private float duration = 0.25f;

        private Vector3 _basePosition;
        private float _remaining;
        private float _strength;
        private bool _shaking;
        private System.Random _random = new(7);

        public bool IsShaking => _shaking;

        public void Configure(GameEventChannels eventChannels)
        {
            if (isActiveAndEnabled && channels != null) channels.OnCameraShake.Unsubscribe(Shake);
            channels = eventChannels;
            if (isActiveAndEnabled && channels != null) channels.OnCameraShake.Subscribe(Shake, replay: false);
        }

        private void OnEnable()
        {
            if (channels != null) channels.OnCameraShake.Subscribe(Shake, replay: false);
        }

        private void OnDisable()
        {
            if (channels != null) channels.OnCameraShake.Unsubscribe(Shake);
            Stop();
        }

        public void Shake(float pixels)
        {
            if (pixels <= 0f) return;
            if (!_shaking) _basePosition = transform.position;
            _shaking = true;
            _strength = Mathf.Max(pixels, _shaking ? _strength : 0f);
            _remaining = duration;
        }

        private void LateUpdate()
        {
            if (!_shaking) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f || Time.timeScale == 0f)
            {
                Stop();
                return;
            }

            int max = Mathf.Max(1, Mathf.RoundToInt(_strength * (_remaining / duration)));
            var offset = new Vector3(_random.Next(-max, max + 1), _random.Next(-max, max + 1), 0f) / PixelsPerUnit;
            transform.position = _basePosition + offset;
        }

        private void Stop()
        {
            if (!_shaking) return;
            _shaking = false;
            _strength = 0f;
            transform.position = _basePosition;
        }
    }
}
